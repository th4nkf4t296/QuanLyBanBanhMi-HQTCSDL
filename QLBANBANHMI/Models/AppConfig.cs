using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QLBANBANHMI.Models
{
    public static class AppConfig
    {
        // Thay tên Server cho đúng với máy bạn (ví dụ: .\SQLEXPRESS hoặc .)
        public static string ConnectionString = @"Server=.;Database=QuanLyBanBanhMi;Integrated Security=True;";
        public static bool IsAdmin { get; set; }
        public static bool IsThuKho { get; set; }
        public static bool IsBanHang { get; set; }
    }
}
