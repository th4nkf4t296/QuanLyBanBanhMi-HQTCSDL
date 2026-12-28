using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QLBANBANHMI.Models
{
    public static class DatabaseHelper
    {
        // Dùng ConnectionString t? AppConfig n?u dã dang nh?p, 
        // ho?c dùng chu?i m?c d?nh n?u dang test:
        public static SqlConnection GetConnection()
        {
            return new SqlConnection(AppConfig.ConnectionString);
        }
    }
}
