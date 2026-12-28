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
    public class BanHangViewModel : ViewModelBase
    {
        private string _maHD;
        public string MaHD { get => _maHD; set { _maHD = value; OnPropertyChanged(); } }

        private string _maBanh;
        public string MaBanh { get => _maBanh; set { _maBanh = value; OnPropertyChanged(); } }

        private string _soLuong;
        public string SoLuong { get => _soLuong; set { _soLuong = value; OnPropertyChanged(); } }

        private ObservableCollection<BanhMiModel> _danhSachBanhMi;
        public ObservableCollection<BanhMiModel> DanhSachBanhMi { get => _danhSachBanhMi; set { _danhSachBanhMi = value; OnPropertyChanged(); } }

        private string _statusMessage;
        public string StatusMessage { get => _statusMessage; set { _statusMessage = value; OnPropertyChanged(); } }

        private string _statusColor = "#10B981";
        public string StatusColor { get => _statusColor; set { _statusColor = value; OnPropertyChanged(); } }

        public ICommand BanHangCommand { get; }
        public ICommand AutoGenerateHDCommand { get; }

        public BanHangViewModel()
        {
            BanHangCommand = new RelayCommand<object>(ThucThiBanHang);
            AutoGenerateHDCommand = new RelayCommand<object>(_ => GenerateHD());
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
                using (var conn = new SqlConnection(AppConfig.ConnectionString))
                using (var cmd = new SqlCommand("SELECT MaBanh, TenBanh, SoLuongTon FROM BanhMi", conn))
                {
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            DanhSachBanhMi.Add(new BanhMiModel
                            {
                                MaBanh = reader["MaBanh"].ToString().Trim(),
                                TenBanh = reader["TenBanh"].ToString(),
                                SoLuongTon = Convert.ToInt32(reader["SoLuongTon"])
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                SetStatus("#F43F5E", "Lỗi tải danh sách bánh mì: " + ex.Message);
            }
        }

        private void SetStatus(string color, string message)
        {
            StatusColor = color;
            StatusMessage = message;
        }

        private void ThucThiBanHang(object obj)
        {
            string hd = (MaHD ?? "").Trim().ToUpper();
            string mb = (MaBanh ?? "").Trim().ToUpper();
            if (string.IsNullOrEmpty(hd) || string.IsNullOrEmpty(mb) || string.IsNullOrWhiteSpace(SoLuong))
            {
                SetStatus("#F43F5E", "Vui lòng nhập đầy đủ Mã HĐ, Mã bánh và Số lượng!");
                return;
            }
            if (hd.Length > 10 || mb.Length > 10)
            {
                SetStatus("#F43F5E", "Mã HĐ và Mã bánh tối đa 10 ký tự (giới hạn CHAR(10))!");
                return;
            }
            if (!int.TryParse(SoLuong.Trim(), out int sl) || sl <= 0)
            {
                SetStatus("#F43F5E", "Số lượng bán phải là số nguyên dương!");
                return;
            }
            if (sl > 50)
            {
                var ok = MessageBox.Show($"Bạn đang bán số lượng lớn ({sl} cái).\nXác nhận tiếp tục lập hóa đơn?",
                    "Cảnh báo số lượng lớn", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (ok != MessageBoxResult.Yes) return;
            }

            using (var conn = new SqlConnection(AppConfig.ConnectionString))
            {
                try
                {
                    conn.Open();

                    // Kiem tra ton kho thuc te truoc khi ban
                    int tonHienTai = -1;
                    using (var cmdStock = new SqlCommand("SELECT SoLuongTon FROM BanhMi WHERE MaBanh = @MaBanh", conn))
                    {
                        cmdStock.Parameters.AddWithValue("@MaBanh", mb);
                        var res = cmdStock.ExecuteScalar();
                        if (res == null || res == DBNull.Value)
                        {
                            SetStatus("#F43F5E", $"Không tìm thấy bánh mì có mã '{mb}'.");
                            return;
                        }
                        tonHienTai = Convert.ToInt32(res);
                    }
                    if (sl > tonHienTai)
                    {
                        SetStatus("#F43F5E", $"Không đủ tồn kho! Hiện chỉ còn {tonHienTai} cái.");
                        return;
                    }

                    using (var cmdCheck = new SqlCommand(
                        "IF NOT EXISTS (SELECT 1 FROM HoaDonBan WHERE MaHD = @MaHD) " +
                        "INSERT INTO HoaDonBan (MaHD, MaKH, MaNV, NgayLap, TongTien) VALUES (@MaHD, 'KH06', 'NV01', GETDATE(), 0)", conn))
                    {
                        cmdCheck.Parameters.AddWithValue("@MaHD", hd);
                        cmdCheck.ExecuteNonQuery();
                    }

                    using (var cmd = new SqlCommand("Sp_ThemChiTietHoaDonAnToan", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@MaHD", hd);
                        cmd.Parameters.AddWithValue("@MaBanh", mb);
                        cmd.Parameters.AddWithValue("@SoLuong", sl);
                        cmd.ExecuteNonQuery();
                    }

                    int conLai = tonHienTai - sl;
                    if (conLai <= 5)
                        SetStatus("#F59E0B", $"Bán thành công! Cảnh báo: '{mb}' chỉ còn {conLai} cái trong kho.");
                    else
                        SetStatus("#10B981", $"Bán hàng thành công! Tồn kho còn lại: {conLai} cái.");

                    MaHD = hd;
                    LoadDanhSachBanhMi();
                }
                catch (SqlException ex)
                {
                    SetStatus("#F43F5E", "Lỗi SQL: " + ex.Message);
                }
            }
        }
    }
}
