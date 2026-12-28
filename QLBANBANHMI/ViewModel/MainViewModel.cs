using QLBANBANHMI.Commands;
using QLBANBANHMI.Models;
using QLBANBANHMI.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace QLBANBANHMI.ViewModel
{
    public class MainViewModel : ViewModelBase
    {
        public Visibility BanHangVisibility => (AppConfig.IsAdmin || AppConfig.IsBanHang) ? Visibility.Visible : Visibility.Collapsed;
        public Visibility NhapKhoVisibility => (AppConfig.IsAdmin || AppConfig.IsThuKho) ? Visibility.Visible : Visibility.Collapsed;
        public Visibility AdminVisibility => AppConfig.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        
        public string UserRoleName 
        {
            get
            {
                if (AppConfig.IsAdmin) return "Vai trò: Quản lý";
                if (AppConfig.IsThuKho) return "Vai trò: Thủ kho";
                return "Vai trò: Nhân viên bán hàng";
            }
        }

        private object _currentView;
        public object CurrentView
        {
            get { return _currentView; }
            set { _currentView = value; OnPropertyChanged(); }
        }

        public ICommand ShowBanHangCommand { get; }
        public ICommand ShowNhapKhoCommand { get; }
        public ICommand ShowThongKeCommand { get; }
        public ICommand ShowSanPhamCommand { get; }
        public ICommand ShowKhachHangCommand { get; }
        public ICommand LogoutCommand { get; }

        public MainViewModel()
        {
            // Mặc định hiển thị Bán Hàng
            CurrentView = new UCBanHang();

            ShowBanHangCommand = new RelayCommand<object>(o => CurrentView = new UCBanHang());
            ShowNhapKhoCommand = new RelayCommand<object>(o => CurrentView = new UCNhapKho());
            ShowThongKeCommand = new RelayCommand<object>(o => CurrentView = new UCThongKe());
            ShowSanPhamCommand = new RelayCommand<object>(o => CurrentView = new UCSanPham());
            ShowKhachHangCommand = new RelayCommand<object>(o => CurrentView = new UCKhachHang());
            LogoutCommand = new RelayCommand<object>(ExecuteLogout);
        }

        private void ExecuteLogout(object obj)
        {
            // Hiển thị lại cửa sổ đăng nhập
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();

            // Đóng cửa sổ chính
            foreach (Window window in Application.Current.Windows)
            {
                if (window is QLBANBANHMI.Views.MainWindow)
                {
                    window.Close();
                    break;
                }
            }
        }
    }
}

