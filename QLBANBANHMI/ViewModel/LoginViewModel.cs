using QLBANBANHMI.Commands;
using QLBANBANHMI.Models;
using QLBANBANHMI.Views;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace QLBANBANHMI.ViewModel
{
    public class LoginViewModel : ViewModelBase
    {
        public string Username { get; set; }

        private string _errorMessage;
        public string ErrorMessage
        {
            get { return _errorMessage; }
            set { _errorMessage = value; OnPropertyChanged(); }
        }

        public ICommand LoginCommand { get; }

        public LoginViewModel()
        {
            LoginCommand = new RelayCommand<PasswordBox>(ExecuteLogin);
        }

        private void ExecuteLogin(PasswordBox passwordBox)
        {
            if (string.IsNullOrEmpty(Username) || passwordBox == null || string.IsNullOrEmpty(passwordBox.Password))
            {
                ErrorMessage = "Vui lòng nhập đầy đủ tài khoản và mật khẩu!";
                return;
            }

            string password = passwordBox.Password;
            // Sử dụng SQL Server Authentication để phân quyền theo Database User
            string connString = $@"Server=DESKTOP-GOIGK5T\SQLEXPRESS;Database=QuanLyBanBanhMi;User Id={Username};Password={password};";

            using (SqlConnection conn = new SqlConnection(connString))
            {
                try
                {
                    conn.Open();

                    bool isAdmin = false;
                    bool isThuKho = false;
                    bool isBanHang = false;

                    using (SqlCommand cmd = new SqlCommand("SELECT IS_MEMBER('db_owner')", conn))
                    {
                        var result = cmd.ExecuteScalar();
                        isAdmin = (result != DBNull.Value) && ((int)result == 1);
                    }

                    using (SqlCommand cmd = new SqlCommand("SELECT IS_MEMBER('Role_ThuKho')", conn))
                    {
                        var result = cmd.ExecuteScalar();
                        isThuKho = (result != DBNull.Value) && ((int)result == 1);
                    }

                    using (SqlCommand cmd = new SqlCommand("SELECT IS_MEMBER('Role_BanHang')", conn))
                    {
                        var result = cmd.ExecuteScalar();
                        isBanHang = (result != DBNull.Value) && ((int)result == 1);
                    }

                    AppConfig.ConnectionString = connString;
                    AppConfig.IsAdmin = isAdmin;
                    AppConfig.IsThuKho = isThuKho;
                    AppConfig.IsBanHang = isBanHang;

                    QLBANBANHMI.Views.MainWindow mainWindow = new QLBANBANHMI.Views.MainWindow();
                    mainWindow.Show();

                    foreach (Window window in Application.Current.Windows)
                    {
                        if (window is LoginWindow)
                        {
                            window.Close();
                            break;
                        }
                    }
                }
                catch (SqlException ex)
                {
                    if (ex.Number == 18456)
                        ErrorMessage = "❌ Sai tên đăng nhập hoặc mật khẩu!";
                    else
                        ErrorMessage = "❌ Lỗi kết nối CSDL: " + ex.Message;
                }
            }
        }
    }
}
