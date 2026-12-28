using QLBANBANHMI.Commands;
using QLBANBANHMI.Models;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Windows.Input;

namespace QLBANBANHMI.ViewModel
{
    public class KhachHangViewModel : ViewModelBase
    {
        private static readonly Regex PhoneRegex = new Regex(@"^0\d{9,10}$");

        public string NewMaKH { get; set; }
        public string NewTenKH { get; set; }
        public string NewSDT { get; set; }

        private string _addStatusMessage;
        public string AddStatusMessage { get => _addStatusMessage; set { _addStatusMessage = value; OnPropertyChanged(); } }
        private string _addStatusColor = "#10B981";
        public string AddStatusColor { get => _addStatusColor; set { _addStatusColor = value; OnPropertyChanged(); } }

        public string SearchSDT { get; set; }
        private DataView _lichSuMuaHang;
        public DataView LichSuMuaHang { get => _lichSuMuaHang; set { _lichSuMuaHang = value; OnPropertyChanged(); } }
        private string _searchStatusMessage;
        public string SearchStatusMessage { get => _searchStatusMessage; set { _searchStatusMessage = value; OnPropertyChanged(); } }
        private string _searchStatusColor = "#10B981";
        public string SearchStatusColor { get => _searchStatusColor; set { _searchStatusColor = value; OnPropertyChanged(); } }

        public ICommand ThemKhachHangCommand { get; }
        public ICommand TimKiemLichSuCommand { get; }

        public KhachHangViewModel()
        {
            ThemKhachHangCommand = new RelayCommand<object>(ThucThiThemKhachHang);
            TimKiemLichSuCommand = new RelayCommand<object>(ThucThiTimKiem);
        }

        private void ThucThiThemKhachHang(object obj)
        {
            string ma = (NewMaKH ?? "").Trim().ToUpper();
            string ten = (NewTenKH ?? "").Trim();
            string sdt = (NewSDT ?? "").Trim();

            if (string.IsNullOrEmpty(ma) || string.IsNullOrEmpty(ten) || string.IsNullOrEmpty(sdt))
            {
                AddStatusColor = "#F43F5E";
                AddStatusMessage = "Vui lòng nhập đầy đủ Mã KH, Tên KH và Số điện thoại!";
                return;
            }
            if (ma.Length > 10 || ten.Length > 100)
            {
                AddStatusColor = "#F43F5E";
                AddStatusMessage = "Mã KH tối đa 10 ký tự và Tên KH tối đa 100 ký tự!";
                return;
            }
            if (!PhoneRegex.IsMatch(sdt))
            {
                AddStatusColor = "#F43F5E";
                AddStatusMessage = "Số điện thoại không hợp lệ (bắt đầu bằng 0, gồm 10–11 chữ số)!";
                return;
            }

            using (var conn = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand("Sp_ThemKhachHangMoi", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@MaKH", ma);
                cmd.Parameters.AddWithValue("@TenKH", ten);
                cmd.Parameters.AddWithValue("@SDT", sdt);

                try
                {
                    conn.Open();
                    string sqlMessage = "";
                    conn.InfoMessage += (_, e) => sqlMessage += e.Message + "\n";
                    cmd.ExecuteNonQuery();

                    if (sqlMessage.Contains("thành công"))
                    {
                        AddStatusColor = "#10B981";
                        AddStatusMessage = sqlMessage.Trim();
                        NewMaKH = NewTenKH = NewSDT = "";
                        OnPropertyChanged(nameof(NewMaKH));
                        OnPropertyChanged(nameof(NewTenKH));
                        OnPropertyChanged(nameof(NewSDT));
                    }
                    else
                    {
                        AddStatusColor = "#F43F5E";
                        AddStatusMessage = string.IsNullOrWhiteSpace(sqlMessage) ? "Không thể thêm khách hàng (có thể trùng mã hoặc SĐT)." : sqlMessage.Trim();
                    }
                }
                catch (Exception ex)
                {
                    AddStatusColor = "#F43F5E";
                    AddStatusMessage = "Lỗi hệ thống: " + ex.Message;
                }
            }
        }

        private void ThucThiTimKiem(object obj)
        {
            LichSuMuaHang = null;
            string sdt = (SearchSDT ?? "").Trim();
            if (!PhoneRegex.IsMatch(sdt))
            {
                SearchStatusColor = "#F43F5E";
                SearchStatusMessage = "Vui lòng nhập SĐT hợp lệ (10–11 chữ số, bắt đầu bằng 0)!";
                return;
            }

            using (var conn = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand("SELECT * FROM dbo.Fn_LayLichSuMuaHangKH(@SDT) ORDER BY NgayLap DESC", conn))
            {
                cmd.Parameters.AddWithValue("@SDT", sdt);
                try
                {
                    var da = new SqlDataAdapter(cmd);
                    var dt = new DataTable();
                    da.Fill(dt);
                    LichSuMuaHang = dt.DefaultView;

                    if (dt.Rows.Count == 0)
                    {
                        SearchStatusColor = "#F59E0B";
                        SearchStatusMessage = "Không tìm thấy lịch sử mua hàng cho SĐT này.";
                    }
                    else
                    {
                        SearchStatusColor = "#10B981";
                        SearchStatusMessage = $"Đã tải {dt.Rows.Count} đơn hàng.";
                    }
                }
                catch (Exception ex)
                {
                    SearchStatusColor = "#F43F5E";
                    SearchStatusMessage = "Lỗi: " + ex.Message;
                }
            }
        }
    }
}
