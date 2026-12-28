using QLBANBANHMI.Commands;
using QLBANBANHMI.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace QLBANBANHMI.ViewModel
{
    public class ThongKeViewModel : ViewModelBase
    {
        public string Thang { get; set; }
        public string Nam { get; set; }

        private DataView _danhSachThongKe;
        public DataView DanhSachThongKe
        {
            get { return _danhSachThongKe; }
            set { _danhSachThongKe = value; OnPropertyChanged(); }
        }

        private DataView _top5BanhMi;
        public DataView Top5BanhMi
        {
            get { return _top5BanhMi; }
            set { _top5BanhMi = value; OnPropertyChanged(); }
        }

        private DataView _doanhThuNhanVien;
        public DataView DoanhThuNhanVien
        {
            get { return _doanhThuNhanVien; }
            set { _doanhThuNhanVien = value; OnPropertyChanged(); }
        }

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

        public ICommand ThongKeCommand { get; }

        public ThongKeViewModel()
        {
            ThongKeCommand = new RelayCommand<object>(ThucThiThongKe);

            // Default to current month/year
            Thang = DateTime.Now.Month.ToString();
            Nam = DateTime.Now.Year.ToString();
        }

        private void ThucThiThongKe(object obj)
        {
            StatusMessage = "";
            DanhSachThongKe = null;
            Top5BanhMi = null;
            DoanhThuNhanVien = null;

            if (string.IsNullOrWhiteSpace(Thang) || string.IsNullOrWhiteSpace(Nam))
            {
                StatusColor = "Red";
                StatusMessage = "❌ Lỗi: Vui lòng nhập đầy đủ Tháng và Năm!";
                return;
            }

            if (!int.TryParse(Thang, out int m) || m < 1 || m > 12)
            {
                StatusColor = "Red";
                StatusMessage = "❌ Lỗi: Tháng không hợp lệ (1-12)!";
                return;
            }

            if (!int.TryParse(Nam, out int y) || y < 2000 || y > 3000)
            {
                StatusColor = "Red";
                StatusMessage = "❌ Lỗi: Năm không hợp lệ!";
                return;
            }

            using (SqlConnection conn = new SqlConnection(AppConfig.ConnectionString))
            {
                // Gọi function Fn_ThongKeDoanhThuThang
                string query = $"SELECT * FROM dbo.Fn_ThongKeDoanhThuThang({m}, {y})";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    try
                    {
                        SqlDataAdapter da = new SqlDataAdapter(cmd);
                        DataTable dt = new DataTable();
                        da.Fill(dt);

                        DanhSachThongKe = dt.DefaultView;

                        if (dt.Rows.Count == 0)
                        {
                            StatusColor = "Orange";
                            StatusMessage = "⚠️ Không có dữ liệu doanh thu trong tháng này.";
                            return; // Dừng tại đây, không tải dữ liệu cho Top 5 và Nhân viên để giao diện trống
                        }
                        else
                        {
                            StatusColor = "Green";
                            StatusMessage = $"✅ Đã tải dữ liệu thành công ({dt.Rows.Count} ngày có doanh thu).";
                        }

                        // Tải thêm Top 5 bánh mì theo Tháng/Năm
                        string queryTop = $@"
                            SELECT TOP 5 
                                bm.MaBanh, 
                                bm.TenBanh, 
                                SUM(ct.SoLuong) AS TongSoLuongBan, 
                                SUM(ct.ThanhTien) AS TongDoanhThuMangLai
                            FROM BanhMi bm
                            JOIN ChiTietHDB ct ON bm.MaBanh = ct.MaBanh
                            JOIN HoaDonBan hd ON ct.MaHD = hd.MaHD
                            WHERE MONTH(hd.NgayLap) = {m} AND YEAR(hd.NgayLap) = {y}
                            GROUP BY bm.MaBanh, bm.TenBanh
                            ORDER BY TongSoLuongBan DESC";
                        using (SqlCommand cmdTop = new SqlCommand(queryTop, conn))
                        {
                            SqlDataAdapter daTop = new SqlDataAdapter(cmdTop);
                            DataTable dtTop = new DataTable();
                            daTop.Fill(dtTop);
                            Top5BanhMi = dtTop.DefaultView;
                        }

                        // Tải thêm Doanh thu nhân viên theo Tháng/Năm mà người dùng nhập (Thay vì View dùng GETDATE)
                        string queryNV = $@"
                            SELECT 
                                nv.MaNV, 
                                nv.TenNV, 
                                COUNT(hd.MaHD) AS SoDonDaBan, 
                                ISNULL(SUM(hd.TongTien), 0) AS TongDoanhThu
                            FROM NhanVien nv
                            LEFT JOIN HoaDonBan hd ON nv.MaNV = hd.MaNV AND MONTH(hd.NgayLap) = {m} AND YEAR(hd.NgayLap) = {y}
                            GROUP BY nv.MaNV, nv.TenNV";
                            
                        using (SqlCommand cmdNV = new SqlCommand(queryNV, conn))
                        {
                            SqlDataAdapter daNV = new SqlDataAdapter(cmdNV);
                            DataTable dtNV = new DataTable();
                            daNV.Fill(dtNV);
                            DoanhThuNhanVien = dtNV.DefaultView;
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
}
