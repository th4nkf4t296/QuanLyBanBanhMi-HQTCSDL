using QLBANBANHMI.Commands;
using QLBANBANHMI.Models;
using System;
using System.Collections.ObjectModel;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Input;

namespace QLBANBANHMI.ViewModel
{
    public class NhapKhoViewModel : ViewModelBase
    {
        private string _maPN;
        public string MaPN { get => _maPN; set { _maPN = value; OnPropertyChanged(); } }
        private string _maNCC;
        public string MaNCC { get => _maNCC; set { _maNCC = value; OnPropertyChanged(); } }
        private string _maNV;
        public string MaNV { get => _maNV; set { _maNV = value; OnPropertyChanged(); } }
        private string _maBanh;
        public string MaBanh { get => _maBanh; set { _maBanh = value; OnPropertyChanged(); } }
        private string _soLuong;
        public string SoLuong { get => _soLuong; set { _soLuong = value; OnPropertyChanged(); } }
        private string _giaNhap;
        public string GiaNhap { get => _giaNhap; set { _giaNhap = value; OnPropertyChanged(); } }

        private ObservableCollection<BanhMiModel> _danhSachBanhMi;
        public ObservableCollection<BanhMiModel> DanhSachBanhMi { get => _danhSachBanhMi; set { _danhSachBanhMi = value; OnPropertyChanged(); } }
        private ObservableCollection<SimpleItem> _danhSachNCC;
        public ObservableCollection<SimpleItem> DanhSachNCC { get => _danhSachNCC; set { _danhSachNCC = value; OnPropertyChanged(); } }
        private ObservableCollection<SimpleItem> _danhSachNV;
        public ObservableCollection<SimpleItem> DanhSachNV { get => _danhSachNV; set { _danhSachNV = value; OnPropertyChanged(); } }

        private string _statusMessage;
        public string StatusMessage { get => _statusMessage; set { _statusMessage = value; OnPropertyChanged(); } }
        private string _statusColor = "#10B981";
        public string StatusColor { get => _statusColor; set { _statusColor = value; OnPropertyChanged(); } }

        public ICommand NhapKhoCommand { get; }
        public ICommand AutoGeneratePNCommand { get; }

        public NhapKhoViewModel()
        {
            NhapKhoCommand = new RelayCommand<object>(ThucThiNhapKho);
            AutoGeneratePNCommand = new RelayCommand<object>(_ => GeneratePN());
            LoadDanhSach();
        }

        private void GeneratePN() => MaPN = "PN" + DateTime.Now.ToString("HHmmssff");

        private void SetStatus(string color, string msg)
        {
            StatusColor = color;
            StatusMessage = msg;
        }

        private void LoadDanhSach()
        {
            DanhSachBanhMi = new ObservableCollection<BanhMiModel>();
            DanhSachNCC = new ObservableCollection<SimpleItem>();
            DanhSachNV = new ObservableCollection<SimpleItem>();
            try
            {
                using (var conn = new SqlConnection(AppConfig.ConnectionString))
                {
                    conn.Open();
                    using (var cmd = new SqlCommand("SELECT MaBanh, TenBanh FROM BanhMi", conn))
                    using (var r = cmd.ExecuteReader())
                        while (r.Read()) DanhSachBanhMi.Add(new BanhMiModel { MaBanh = r["MaBanh"].ToString().Trim(), TenBanh = r["TenBanh"].ToString() });

                    using (var cmd = new SqlCommand("SELECT MaNCC, TenNCC FROM NhaCungCap", conn))
                    using (var r = cmd.ExecuteReader())
                        while (r.Read()) DanhSachNCC.Add(new SimpleItem { Id = r["MaNCC"].ToString().Trim(), Name = r["TenNCC"].ToString() });

                    using (var cmd = new SqlCommand("SELECT MaNV, TenNV FROM NhanVien", conn))
                    using (var r = cmd.ExecuteReader())
                        while (r.Read()) DanhSachNV.Add(new SimpleItem { Id = r["MaNV"].ToString().Trim(), Name = r["TenNV"].ToString() });
                }
            }
            catch (Exception ex)
            {
                SetStatus("#F43F5E", "Lỗi tải dữ liệu nhập kho: " + ex.Message);
            }
        }

        private void ThucThiNhapKho(object obj)
        {
            string pn = (MaPN ?? "").Trim().ToUpper();
            string ncc = (MaNCC ?? "").Trim();
            string nv = (MaNV ?? "").Trim();
            string mb = (MaBanh ?? "").Trim();

            if (string.IsNullOrEmpty(pn) || string.IsNullOrEmpty(ncc) || string.IsNullOrEmpty(nv) ||
                string.IsNullOrEmpty(mb) || string.IsNullOrWhiteSpace(SoLuong) || string.IsNullOrWhiteSpace(GiaNhap))
            {
                SetStatus("#F43F5E", "Vui lòng nhập đầy đủ thông tin phiếu nhập!");
                return;
            }
            if (pn.Length > 10)
            {
                SetStatus("#F43F5E", "Mã phiếu nhập tối đa 10 ký tự (CHAR(10))!");
                return;
            }
            if (!int.TryParse(SoLuong.Trim(), out int sl) || sl <= 0)
            {
                SetStatus("#F43F5E", "Số lượng nhập phải là số nguyên lớn hơn 0!");
                return;
            }
            if (!decimal.TryParse(GiaNhap.Trim(), out decimal gia) || gia <= 0)
            {
                SetStatus("#F43F5E", "Giá nhập phải lớn hơn 0₫!");
                return;
            }

            decimal total = sl * gia;
            if (total >= 10_000_000m)
            {
                var ok = MessageBox.Show($"Tổng giá trị nhập kho lớn ({total:N0}₫).\nXác nhận tiếp tục nhập kho?",
                    "Cảnh báo giá trị lớn", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (ok != MessageBoxResult.Yes) return;
            }

            using (var conn = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand("Sp_NhapKhoBanhMi", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@MaPN", pn);
                cmd.Parameters.AddWithValue("@MaNCC", ncc);
                cmd.Parameters.AddWithValue("@MaNV", nv);
                cmd.Parameters.AddWithValue("@MaBanh", mb);
                cmd.Parameters.AddWithValue("@SoLuong", sl);
                cmd.Parameters.AddWithValue("@GiaNhap", gia);

                try
                {
                    conn.Open();
                    cmd.ExecuteNonQuery();
                    SetStatus("#10B981", $"Nhập kho thành công! Phiếu {pn} — Tổng: {total:N0}₫.");
                    SoLuong = "";
                    GiaNhap = "";
                }
                catch (SqlException ex)
                {
                    SetStatus("#F43F5E", "Lỗi SQL: " + ex.Message);
                }
            }
        }
    }
}
