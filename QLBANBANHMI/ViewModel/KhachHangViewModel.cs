using QLBANBANHMI.Commands;
using QLBANBANHMI.Models;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Input;

namespace QLBANBANHMI.ViewModel
{
    public class KhachHangViewModel : ViewModelBase
    {
        // Add Customer Fields
        public string NewMaKH { get; set; }
        public string NewTenKH { get; set; }
        public string NewSDT { get; set; }

        private string _addStatusMessage;
        public string AddStatusMessage
        {
            get { return _addStatusMessage; }
            set { _addStatusMessage = value; OnPropertyChanged(); }
        }

        private string _addStatusColor = "Green";
        public string AddStatusColor
        {
            get { return _addStatusColor; }
            set { _addStatusColor = value; OnPropertyChanged(); }
        }

        // Search History Fields
        public string SearchSDT { get; set; }

        private DataView _lichSuMuaHang;
        public DataView LichSuMuaHang
        {
            get { return _lichSuMuaHang; }
            set { _lichSuMuaHang = value; OnPropertyChanged(); }
        }

        private string _searchStatusMessage;
        public string SearchStatusMessage
        {
            get { return _searchStatusMessage; }
            set { _searchStatusMessage = value; OnPropertyChanged(); }
        }

        private string _searchStatusColor = "Green";
        public string SearchStatusColor
        {
            get { return _searchStatusColor; }
            set { _searchStatusColor = value; OnPropertyChanged(); }
        }

        // Commands
        public ICommand ThemKhachHangCommand { get; }
        public ICommand TimKiemLichSuCommand { get; }

        public KhachHangViewModel()
        {
            ThemKhachHangCommand = new RelayCommand<object>(ThucThiThemKhachHang);
            TimKiemLichSuCommand = new RelayCommand<object>(ThucThiTimKiem);
        }

        private void ThucThiThemKhachHang(object obj)
        {
            AddStatusMessage = "";
            if (string.IsNullOrWhiteSpace(NewMaKH) || string.IsNullOrWhiteSpace(NewTenKH) || string.IsNullOrWhiteSpace(NewSDT))
            {
                AddStatusColor = "Red";
                AddStatusMessage = "❌ Lỗi: Vui lòng nhập đầy đủ thông tin!";
                return;
            }

            using (SqlConnection conn = new SqlConnection(AppConfig.ConnectionString))
            {
                using (SqlCommand cmd = new SqlCommand("Sp_ThemKhachHangMoi", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@MaKH", NewMaKH);
                    cmd.Parameters.AddWithValue("@TenKH", NewTenKH);
                    cmd.Parameters.AddWithValue("@SDT", NewSDT);

                    try
                    {
                        conn.Open();
                        // Notice: PRINT statements in SQL Server raise InfoMessage events in ADO.NET
                        // So we hook into it to get the response message.
                        string sqlMessage = "";
                        conn.InfoMessage += delegate (object sender, SqlInfoMessageEventArgs e)
                        {
                            sqlMessage += e.Message + "\n";
                        };

                        cmd.ExecuteNonQuery();

                        if (sqlMessage.Contains("thành công"))
                        {
                            AddStatusColor = "Green";
                            AddStatusMessage = "✅ " + sqlMessage.Trim();
                            
                            // Clear fields
                            NewMaKH = "";
                            NewTenKH = "";
                            NewSDT = "";
                            OnPropertyChanged(nameof(NewMaKH));
                            OnPropertyChanged(nameof(NewTenKH));
                            OnPropertyChanged(nameof(NewSDT));
                        }
                        else
                        {
                            AddStatusColor = "Red";
                            AddStatusMessage = "❌ " + sqlMessage.Trim();
                        }
                    }
                    catch (Exception ex)
                    {
                        AddStatusColor = "Red";
                        AddStatusMessage = "❌ Lỗi hệ thống: " + ex.Message;
                    }
                }
            }
        }

        private void ThucThiTimKiem(object obj)
        {
            SearchStatusMessage = "";
            LichSuMuaHang = null;
            
            if (string.IsNullOrWhiteSpace(SearchSDT))
            {
                SearchStatusColor = "Red";
                SearchStatusMessage = "❌ Vui lòng nhập Số điện thoại!";
                return;
            }

            using (SqlConnection conn = new SqlConnection(AppConfig.ConnectionString))
            {
                string query = $"SELECT * FROM dbo.Fn_LayLichSuMuaHangKH(@SDT) ORDER BY NgayLap DESC";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SDT", SearchSDT);
                    try
                    {
                        SqlDataAdapter da = new SqlDataAdapter(cmd);
                        DataTable dt = new DataTable();
                        da.Fill(dt);

                        LichSuMuaHang = dt.DefaultView;

                        if (dt.Rows.Count == 0)
                        {
                            SearchStatusColor = "Orange";
                            SearchStatusMessage = "⚠️ Không tìm thấy lịch sử mua hàng cho SĐT này.";
                        }
                        else
                        {
                            SearchStatusColor = "Green";
                            SearchStatusMessage = $"✅ Đã tải dữ liệu thành công ({dt.Rows.Count} đơn hàng).";
                        }
                    }
                    catch (Exception ex)
                    {
                        SearchStatusColor = "Red";
                        SearchStatusMessage = "❌ Lỗi: " + ex.Message;
                    }
                }
            }
        }
    }
}
