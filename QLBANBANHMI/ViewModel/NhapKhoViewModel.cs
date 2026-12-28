using QLBANBANHMI.Commands;
using QLBANBANHMI.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace QLBANBANHMI.ViewModel
{
    public class NhapKhoViewModel : ViewModelBase
    {
        private string _maPN;
        public string MaPN { get { return _maPN; } set { _maPN = value; OnPropertyChanged(); } }
        private string _maNCC;
        public string MaNCC { get { return _maNCC; } set { _maNCC = value; OnPropertyChanged(); } }
        private string _maNV;
        public string MaNV { get { return _maNV; } set { _maNV = value; OnPropertyChanged(); } }
        private string _maBanh;
        public string MaBanh { get { return _maBanh; } set { _maBanh = value; OnPropertyChanged(); } }
        private string _soLuong;
        public string SoLuong { get { return _soLuong; } set { _soLuong = value; OnPropertyChanged(); } }
        private string _giaNhap;
        public string GiaNhap { get { return _giaNhap; } set { _giaNhap = value; OnPropertyChanged(); } }

        private ObservableCollection<BanhMiModel> _danhSachBanhMi;
        public ObservableCollection<BanhMiModel> DanhSachBanhMi
        { get { return _danhSachBanhMi; } set { _danhSachBanhMi = value; OnPropertyChanged(); } }

        private ObservableCollection<SimpleItem> _danhSachNCC;
        public ObservableCollection<SimpleItem> DanhSachNCC
        { get { return _danhSachNCC; } set { _danhSachNCC = value; OnPropertyChanged(); } }

        private ObservableCollection<SimpleItem> _danhSachNV;
        public ObservableCollection<SimpleItem> DanhSachNV
        { get { return _danhSachNV; } set { _danhSachNV = value; OnPropertyChanged(); } }

        private string _statusMessage;
        public string StatusMessage
        {
            get { return _statusMessage; }
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        private string _statusColor = "Green";
        public string StatusColor
        {
            get { return _statusColor; }
            set { _statusColor = value; OnPropertyChanged(); }
        }

        public ICommand NhapKhoCommand { get; }
        public ICommand AutoGeneratePNCommand { get; }

        public NhapKhoViewModel()
        {
            NhapKhoCommand = new RelayCommand<object>(ThucThiNhapKho);
            AutoGeneratePNCommand = new RelayCommand<object>((p) => GeneratePN());
            LoadDanhSachBanhMi();
        }

        private void GeneratePN()
        {
            MaPN = "PN" + DateTime.Now.ToString("HHmmssff");
        }

        private void LoadDanhSachBanhMi()
        {
            DanhSachBanhMi = new ObservableCollection<BanhMiModel>();
            DanhSachNCC = new ObservableCollection<SimpleItem>();
            DanhSachNV = new ObservableCollection<SimpleItem>();
            try
            {
                using (SqlConnection conn = new SqlConnection(AppConfig.ConnectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("SELECT MaBanh, TenBanh FROM BanhMi", conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            DanhSachBanhMi.Add(new BanhMiModel
                            {
                                MaBanh = reader["MaBanh"].ToString(),
                                TenBanh = reader["TenBanh"].ToString()
                            });
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand("SELECT MaNCC, TenNCC FROM NhaCungCap", conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            DanhSachNCC.Add(new SimpleItem { Id = reader["MaNCC"].ToString(), Name = reader["TenNCC"].ToString() });
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand("SELECT MaNV, TenNV FROM NhanVien", conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            DanhSachNV.Add(new SimpleItem { Id = reader["MaNV"].ToString(), Name = reader["TenNV"].ToString() });
                        }
                    }
                }
            }
            catch { }
        }

        private void ThucThiNhapKho(object obj)
        {
            StatusMessage = "";

            if (string.IsNullOrWhiteSpace(MaPN) || string.IsNullOrWhiteSpace(MaNCC) ||
                string.IsNullOrWhiteSpace(MaNV) || string.IsNullOrWhiteSpace(MaBanh) ||
                string.IsNullOrWhiteSpace(SoLuong) || string.IsNullOrWhiteSpace(GiaNhap))
            {
                StatusColor = "Red";
                StatusMessage = "❌ Lỗi: Vui lòng nhập đầy đủ thông tin!";
                return;
            }

            if (!int.TryParse(SoLuong, out int sl) || sl <= 0)
            {
                StatusColor = "Red";
                StatusMessage = "❌ Lỗi: Số lượng nhập phải là số nguyên lớn hơn 0!";
                return;
            }

            if (!decimal.TryParse(GiaNhap, out decimal gia) || gia <= 0)
            {
                StatusColor = "Red";
                StatusMessage = "❌ Lỗi: Giá nhập phải lớn hơn 0!";
                return;
            }

            using (SqlConnection conn = new SqlConnection(AppConfig.ConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand("Sp_NhapKhoBanhMi", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@MaPN", MaPN);
                    cmd.Parameters.AddWithValue("@MaNCC", MaNCC);
                    cmd.Parameters.AddWithValue("@MaNV", MaNV);
                    cmd.Parameters.AddWithValue("@MaBanh", MaBanh);
                    cmd.Parameters.AddWithValue("@SoLuong", sl);
                    cmd.Parameters.AddWithValue("@GiaNhap", gia);

                    try
                    {
                        conn.Open();
                        cmd.ExecuteNonQuery();
                        StatusColor = "Green";
                        StatusMessage = "✅ Nhập kho thành công!";
                    }
                    catch (SqlException ex)
                    {
                        StatusColor = "Red";
                        StatusMessage = "❌ Lỗi: " + ex.Message;
                    }
                }
            }
        }
    }
}
