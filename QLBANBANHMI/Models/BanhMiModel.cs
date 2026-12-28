using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QLBANBANHMI.Models
{
    public class BanhMiModel
    {
        public string MaBanh { get; set; }
        public string TenBanh { get; set; }
        public string MaDM { get; set; }
        public string TenDM { get; set; }
        public decimal GiaBan { get; set; }
        public int SoLuongTon { get; set; }
        public string MoTa { get; set; }
    }
}
