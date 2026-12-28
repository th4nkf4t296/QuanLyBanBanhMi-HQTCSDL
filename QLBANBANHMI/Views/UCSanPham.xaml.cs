using QLBANBANHMI.ViewModel;
using System.Windows.Controls;

namespace QLBANBANHMI.Views
{
    public partial class UCSanPham : UserControl
    {
        public UCSanPham()
        {
            InitializeComponent();
            this.DataContext = new SanPhamViewModel();
        }
    }
}
