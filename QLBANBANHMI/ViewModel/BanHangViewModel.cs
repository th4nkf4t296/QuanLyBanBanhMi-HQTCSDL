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
    public class BanHangViewModel : ViewModelBase
    {
        private string _maHD;
        public string MaHD
        { get { return _maHD; } set { _maHD = value; OnPropertyChanged(); } }

        private string _maBanh;
        public string MaBanh
        { get { return _maBanh; } set { _maBanh = value; OnPropertyChanged(); } }

        private string _soLuong;
        public string SoLuong
        { get { return _soLuong; } set { _soLuong = value; OnPropertyChanged(); } }

        private ObservableCollection<BanhMiModel> _danhSachBanhMi;
        public ObservableCollection<BanhMiModel> DanhSachBanhMi
        { get { return _danhSachBanhMi; } set { _danhSachBanhMi = value; OnPropertyChanged(); } }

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

        public ICommand BanHangCommand { get; }
        public ICommand AutoGenerateHDCommand { get; }

        public BanHangViewModel()
        {
            BanHangCommand = new RelayCommand<object>(ThucThiBanHang);
            AutoGenerateHDCommand = new RelayCommand<object>((p) => GenerateHD());
            LoadDanhSachBanhMi();
        }

        private void GenerateHD()
        {
            MaHD = "HD" + DateTime.Now.ToString("HHmmssff");
        }

        private void LoadDanhSachBanhMi()
        {
            DanhSachBanhMi = new ObservableCollection<BanhMiModel>();
            try
            {
                using (SqlConnection conn = new SqlConnection(AppConfig.ConnectionString))
                {
                    conn.Open();
                    SqlCommand cmd = new SqlCommand("SELECT MaBanh, TenBanh FROM BanhMi", conn);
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
                }
            }
            catch { }
        }

        private void ThucThiBanHang(object obj)
        {
            StatusMessage = "";

            if (string.IsNullOrWhiteSpace(MaHD) || string.IsNullOrWhiteSpace(MaBanh) || string.IsNullOrWhiteSpace(SoLuong))
            {
                StatusColor = "Red";
                StatusMessage = "❌ Lỗi: Vui lòng nhập đầy đủ thông tin!";
                return;
            }

            if (!int.TryParse(SoLuong, out int sl) || sl <= 0)
            {
                StatusColor = "Red";
                StatusMessage = "❌ Lỗi: Số lượng phải là số nguyên lớn hơn 0!";
                return;
            }

            // Kết nối trực tiếp ADO.NET
            using (SqlConnection conn = new SqlConnection(AppConfig.ConnectionString))
            {
                try
                {
                    conn.Open();

                    // Tự động tạo vỏ hóa đơn nếu chưa tồn tại (gán mặc định Khách Vãng Lai KH06, Nhân viên NV01)
                    string checkInvoice = "IF NOT EXISTS (SELECT 1 FROM HoaDonBan WHERE MaHD = @MaHD) " +
                                          "INSERT INTO HoaDonBan (MaHD, MaKH, MaNV, NgayLap, TongTien) VALUES (@MaHD, 'KH06', 'NV01', GETDATE(), 0)";
                    using (SqlCommand cmdCheck = new SqlCommand(checkInvoice, conn))
                    {
                        cmdCheck.Parameters.AddWithValue("@MaHD", MaHD);
                        cmdCheck.ExecuteNonQuery();
                    }

                    using (SqlCommand cmd = new SqlCommand("Sp_ThemChiTietHoaDonAnToan", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@MaHD", MaHD);
                        cmd.Parameters.AddWithValue("@MaBanh", MaBanh);
                        cmd.Parameters.AddWithValue("@SoLuong", sl);

                        cmd.ExecuteNonQuery(); // Gọi SP để xử lý Transaction trong SQL
                        StatusColor = "Green";
                        StatusMessage = "✅ Bán hàng thành công!";
                    }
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

