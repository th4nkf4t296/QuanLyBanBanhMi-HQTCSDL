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
        public ObservableCollection<BanhMiModel> ListBanhMi { get => _listBanhMi; set { _listBanhMi = value; OnPropertyChanged(); } }

        private ObservableCollection<DanhMucModel> _listDanhMuc;
        public ObservableCollection<DanhMucModel> ListDanhMuc { get => _listDanhMuc; set { _listDanhMuc = value; OnPropertyChanged(); } }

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
            using (var conn = DatabaseHelper.GetConnection())
            using (var cmd = new SqlCommand("SELECT MaDM, TenDM FROM DanhMucBanh", conn))
            {
                try
                {
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            ListDanhMuc.Add(new DanhMucModel
                            {
                                MaDM = reader["MaDM"].ToString().Trim(),
                                TenDM = reader["TenDM"].ToString()
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi tải danh mục: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void LoadData()
        {
            ListBanhMi.Clear();
            using (var conn = DatabaseHelper.GetConnection())
            using (var cmd = new SqlCommand(
                "SELECT b.MaBanh, b.TenBanh, b.MaDM, d.TenDM, b.GiaBan, b.SoLuongTon, b.MoTa " +
                "FROM BanhMi b JOIN DanhMucBanh d ON b.MaDM = d.MaDM", conn))
            {
                try
                {
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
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
                                MoTa = reader["MoTa"] == DBNull.Value ? "" : reader["MoTa"].ToString()
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi tải dữ liệu bánh mì: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private bool ValidateInput(out string ma, out string ten, out string dm, out string moTa)
        {
            ma = (MaBanh ?? "").Trim().ToUpper();
            ten = (TenBanh ?? "").Trim();
            dm = (SelectedMaDM ?? "").Trim();
            moTa = (MoTa ?? "").Trim();

            if (ma.Length == 0 || ten.Length == 0 || dm.Length == 0)
            {
                MessageBox.Show("Vui lòng nhập đầy đủ Mã bánh, Tên bánh và Danh mục!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (ma.Length > 10)
            {
                MessageBox.Show("Mã bánh tối đa 10 ký tự (CHAR(10))!", "Vượt giới hạn", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (ten.Length > 100 || moTa.Length > 255)
            {
                MessageBox.Show("Tên bánh tối đa 100 ký tự và Mô tả tối đa 255 ký tự!", "Vượt giới hạn", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (GiaBan <= 0)
            {
                MessageBox.Show("Giá bán phải lớn hơn 0₫!", "Ràng buộc giá", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private bool CanExecuteAdd(object obj) => !string.IsNullOrWhiteSpace(MaBanh) && !string.IsNullOrWhiteSpace(TenBanh) && !string.IsNullOrWhiteSpace(SelectedMaDM);
        private bool CanExecuteUpdate(object obj) => SelectedBanhMi != null && !string.IsNullOrWhiteSpace(MaBanh);
        private bool CanExecuteDelete(object obj) => SelectedBanhMi != null && !string.IsNullOrWhiteSpace(MaBanh);

        private void ExecuteAdd(object obj)
        {
            if (!ValidateInput(out var ma, out var ten, out var dm, out var moTa)) return;

            using (var conn = DatabaseHelper.GetConnection())
            {
                try
                {
                    conn.Open();
                    using (var chk = new SqlCommand("SELECT COUNT(1) FROM BanhMi WHERE MaBanh = @MaBanh", conn))
                    {
                        chk.Parameters.AddWithValue("@MaBanh", ma);
                        if (Convert.ToInt32(chk.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show($"Mã bánh '{ma}' đã tồn tại!", "Trùng khóa chính", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }
                    using (var cmd = new SqlCommand("INSERT INTO BanhMi (MaBanh, TenBanh, MaDM, GiaBan, SoLuongTon, MoTa) VALUES (@MaBanh, @TenBanh, @MaDM, @GiaBan, 0, @MoTa)", conn))
                    {
                        cmd.Parameters.AddWithValue("@MaBanh", ma);
                        cmd.Parameters.AddWithValue("@TenBanh", ten);
                        cmd.Parameters.AddWithValue("@MaDM", dm);
                        cmd.Parameters.AddWithValue("@GiaBan", GiaBan);
                        cmd.Parameters.AddWithValue("@MoTa", string.IsNullOrEmpty(moTa) ? (object)DBNull.Value : moTa);
                        cmd.ExecuteNonQuery();
                    }
                    MessageBox.Show($"Đã thêm sản phẩm '{ten}' (tồn kho ban đầu: 0 — dùng chức năng Nhập kho để cộng hàng).", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadData();
                    ExecuteClear(null);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi thêm sản phẩm: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExecuteUpdate(object obj)
        {
            if (!ValidateInput(out var ma, out var ten, out var dm, out var moTa)) return;

            // Canh bao neu thay doi gia qua 50%
            if (SelectedBanhMi != null && SelectedBanhMi.GiaBan > 0)
            {
                var diffRatio = Math.Abs(GiaBan - SelectedBanhMi.GiaBan) / SelectedBanhMi.GiaBan;
                if (diffRatio > 0.5m)
                {
                    var ok = MessageBox.Show(
                        $"Giá bán thay đổi quá 50% (từ {SelectedBanhMi.GiaBan:N0}₫ thành {GiaBan:N0}₫).\nBạn chắc chắn muốn cập nhật?",
                        "Cảnh báo biến động giá", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (ok != MessageBoxResult.Yes) return;
                }
            }

            using (var conn = DatabaseHelper.GetConnection())
            using (var cmd = new SqlCommand("UPDATE BanhMi SET TenBanh=@TenBanh, MaDM=@MaDM, GiaBan=@GiaBan, MoTa=@MoTa WHERE MaBanh=@MaBanh", conn))
            {
                try
                {
                    conn.Open();
                    cmd.Parameters.AddWithValue("@MaBanh", ma);
                    cmd.Parameters.AddWithValue("@TenBanh", ten);
                    cmd.Parameters.AddWithValue("@MaDM", dm);
                    cmd.Parameters.AddWithValue("@GiaBan", GiaBan);
                    cmd.Parameters.AddWithValue("@MoTa", string.IsNullOrEmpty(moTa) ? (object)DBNull.Value : moTa);
                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Cập nhật sản phẩm thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadData();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi cập nhật: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExecuteDelete(object obj)
        {
            var ma = (MaBanh ?? "").Trim();
            var result = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa bánh mì '{TenBanh}' ({ma})?\nLưu ý: Sản phẩm đã phát sinh hóa đơn sẽ bị chặn bởi khóa ngoại.",
                "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result != MessageBoxResult.Yes) return;

            using (var conn = DatabaseHelper.GetConnection())
            using (var cmd = new SqlCommand("DELETE FROM BanhMi WHERE MaBanh=@MaBanh", conn))
            {
                try
                {
                    conn.Open();
                    cmd.Parameters.AddWithValue("@MaBanh", ma);
                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Xóa sản phẩm thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadData();
                    ExecuteClear(null);
                }
                catch (SqlException ex)
                {
                    MessageBox.Show("Không thể xóa sản phẩm (ràng buộc khóa ngoại / đã phát sinh giao dịch): " + ex.Message, "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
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
