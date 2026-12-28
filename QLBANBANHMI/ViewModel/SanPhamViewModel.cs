using QLBANBANHMI.Commands;
using QLBANBANHMI.Models;
using System;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Input;

namespace QLBANBANHMI.ViewModel
{
    public class SanPhamViewModel : ViewModelBase
    {
        private ObservableCollection<BanhMiModel> _listBanhMi;
        public ObservableCollection<BanhMiModel> ListBanhMi
        {
            get => _listBanhMi;
            set { _listBanhMi = value; OnPropertyChanged(); }
        }

        private ObservableCollection<DanhMucModel> _listDanhMuc;
        public ObservableCollection<DanhMucModel> ListDanhMuc
        {
            get => _listDanhMuc;
            set { _listDanhMuc = value; OnPropertyChanged(); }
        }

        private BanhMiModel _selectedBanhMi;
        public BanhMiModel SelectedBanhMi
        {
            get => _selectedBanhMi;
            set
            {
                _selectedBanhMi = value;
                OnPropertyChanged();
                if (_selectedBanhMi != null)
                {
                    MaBanh = _selectedBanhMi.MaBanh;
                    TenBanh = _selectedBanhMi.TenBanh;
                    SelectedMaDM = _selectedBanhMi.MaDM;
                    GiaBan = _selectedBanhMi.GiaBan;
                    MoTa = _selectedBanhMi.MoTa;
                    // Không cho phép sửa SoLuongTon trực tiếp qua giao diện này
                }
            }
        }

        private string _maBanh;
        public string MaBanh { get => _maBanh; set { _maBanh = value; OnPropertyChanged(); } }

        private string _tenBanh;
        public string TenBanh { get => _tenBanh; set { _tenBanh = value; OnPropertyChanged(); } }

        private string _selectedMaDM;
        public string SelectedMaDM { get => _selectedMaDM; set { _selectedMaDM = value; OnPropertyChanged(); } }

        private decimal _giaBan;
        public decimal GiaBan { get => _giaBan; set { _giaBan = value; OnPropertyChanged(); } }

        private string _moTa;
        public string MoTa { get => _moTa; set { _moTa = value; OnPropertyChanged(); } }

        public ICommand AddCommand { get; }
        public ICommand UpdateCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand ClearCommand { get; }

        public SanPhamViewModel()
        {
            ListBanhMi = new ObservableCollection<BanhMiModel>();
            ListDanhMuc = new ObservableCollection<DanhMucModel>();

            LoadDanhMuc();
            LoadData();

            AddCommand = new RelayCommand<object>(ExecuteAdd, CanExecuteAdd);
            UpdateCommand = new RelayCommand<object>(ExecuteUpdate, CanExecuteUpdate);
            DeleteCommand = new RelayCommand<object>(ExecuteDelete, CanExecuteDelete);
            ClearCommand = new RelayCommand<object>(ExecuteClear);
        }

        private void LoadDanhMuc()
        {
            ListDanhMuc.Clear();
            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string query = "SELECT MaDM, TenDM FROM DanhMucBanh";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        ListDanhMuc.Add(new DanhMucModel
                        {
                            MaDM = reader["MaDM"].ToString().Trim(),
                            TenDM = reader["TenDM"].ToString()
                        });
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi tải danh mục: " + ex.Message);
                }
            }
        }

        private void LoadData()
        {
            ListBanhMi.Clear();
            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string query = @"
                        SELECT b.MaBanh, b.TenBanh, b.MaDM, d.TenDM, b.GiaBan, b.SoLuongTon, b.MoTa
                        FROM BanhMi b
                        JOIN DanhMucBanh d ON b.MaDM = d.MaDM";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        ListBanhMi.Add(new BanhMiModel
                        {
                            MaBanh = reader["MaBanh"].ToString().Trim(),
                            TenBanh = reader["TenBanh"].ToString(),
                            MaDM = reader["MaDM"].ToString().Trim(),
                            TenDM = reader["TenDM"].ToString(),
                            GiaBan = Convert.ToDecimal(reader["GiaBan"]),
                            SoLuongTon = Convert.ToInt32(reader["SoLuongTon"]),
                            MoTa = reader["MoTa"].ToString()
                        });
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi tải dữ liệu bánh mì: " + ex.Message);
                }
            }
        }

        private bool CanExecuteAdd(object obj) => !string.IsNullOrEmpty(MaBanh) && !string.IsNullOrEmpty(TenBanh) && !string.IsNullOrEmpty(SelectedMaDM);
        
        private void ExecuteAdd(object obj)
        {
            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string query = "INSERT INTO BanhMi (MaBanh, TenBanh, MaDM, GiaBan, SoLuongTon, MoTa) VALUES (@MaBanh, @TenBanh, @MaDM, @GiaBan, 0, @MoTa)";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@MaBanh", MaBanh);
                    cmd.Parameters.AddWithValue("@TenBanh", TenBanh);
                    cmd.Parameters.AddWithValue("@MaDM", SelectedMaDM);
                    cmd.Parameters.AddWithValue("@GiaBan", GiaBan);
                    cmd.Parameters.AddWithValue("@MoTa", MoTa ?? (object)DBNull.Value);

                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Thêm sản phẩm thành công!");
                    LoadData();
                    ExecuteClear(null);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi thêm: " + ex.Message);
                }
            }
        }

        private bool CanExecuteUpdate(object obj) => SelectedBanhMi != null && !string.IsNullOrEmpty(MaBanh);

        private void ExecuteUpdate(object obj)
        {
            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    string query = "UPDATE BanhMi SET TenBanh=@TenBanh, MaDM=@MaDM, GiaBan=@GiaBan, MoTa=@MoTa WHERE MaBanh=@MaBanh";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@MaBanh", MaBanh);
                    cmd.Parameters.AddWithValue("@TenBanh", TenBanh);
                    cmd.Parameters.AddWithValue("@MaDM", SelectedMaDM);
                    cmd.Parameters.AddWithValue("@GiaBan", GiaBan);
                    cmd.Parameters.AddWithValue("@MoTa", MoTa ?? (object)DBNull.Value);

                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Cập nhật sản phẩm thành công!");
                    LoadData();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi cập nhật: " + ex.Message);
                }
            }
        }

        private bool CanExecuteDelete(object obj) => SelectedBanhMi != null && !string.IsNullOrEmpty(MaBanh);

        private void ExecuteDelete(object obj)
        {
            var result = MessageBox.Show("Bạn có chắc chắn muốn xóa bánh mì này không?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                using (SqlConnection conn = DatabaseHelper.GetConnection())
                {
                    try
                    {
                        conn.Open();
                        string query = "DELETE FROM BanhMi WHERE MaBanh=@MaBanh";
                        SqlCommand cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@MaBanh", MaBanh);

                        cmd.ExecuteNonQuery();
                        MessageBox.Show("Xóa sản phẩm thành công!");
                        LoadData();
                        ExecuteClear(null);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Lỗi xóa (Có thể sản phẩm đã phát sinh giao dịch): " + ex.Message);
                    }
                }
            }
        }

        private void ExecuteClear(object obj)
        {
            SelectedBanhMi = null;
            MaBanh = string.Empty;
            TenBanh = string.Empty;
            SelectedMaDM = null;
            GiaBan = 0;
            MoTa = string.Empty;
        }
    }
}
