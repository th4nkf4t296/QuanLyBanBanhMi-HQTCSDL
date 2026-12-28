CREATE DATABASE QuanLyBanBanhMi;
GO
USE QuanLyBanBanhMi;
GO

-- 1. Bảng KhachHang: Quản lý thông tin khách. 
-- Ràng buộc: Số điện thoại là duy nhất (UNIQUE), điểm tích lũy mặc định là 0 (DEFAULT), không được âm (CHECK).
CREATE TABLE KhachHang (
    MaKH CHAR(10) PRIMARY KEY,
    TenKH NVARCHAR(100) NOT NULL,
    SoDienThoai VARCHAR(15) UNIQUE, 
    DiemTichLuy INT DEFAULT 0 CHECK (DiemTichLuy >= 0),
    HangThanhVien NVARCHAR(30) DEFAULT N'Đồng'
);

-- 2. Bảng ChucVu: Lưu trữ thông tin chức vụ nhân viên.
CREATE TABLE ChucVu (
    MaCV CHAR(10) PRIMARY KEY,
    TenCV NVARCHAR(50) NOT NULL,
    PhuCap DECIMAL(18, 2) DEFAULT 0 CHECK (PhuCap >= 0)
);

-- 3. Bảng NhanVien: Quản lý nhân sự.
CREATE TABLE NhanVien (
    MaNV CHAR(10) PRIMARY KEY,
    TenNV NVARCHAR(100) NOT NULL,
    MaCV CHAR(10) FOREIGN KEY REFERENCES ChucVu(MaCV),
    NgayVaoLam DATE DEFAULT GETDATE(),
    TrangThai NVARCHAR(50) DEFAULT N'Đang làm việc'
);

-- 4. Bảng DanhMucBanh: Phân loại bánh (bánh mì mặn, ngọt, chay...).
CREATE TABLE DanhMucBanh (
    MaDM CHAR(10) PRIMARY KEY,
    TenDM NVARCHAR(100) NOT NULL UNIQUE
);

-- 5. Bảng BanhMi: Lưu trữ thông tin sản phẩm.
CREATE TABLE BanhMi (
    MaBanh CHAR(10) PRIMARY KEY,
    TenBanh NVARCHAR(100) NOT NULL,
    MaDM CHAR(10) FOREIGN KEY REFERENCES DanhMucBanh(MaDM),
    GiaBan DECIMAL(18, 2) CHECK (GiaBan > 0),
    SoLuongTon INT DEFAULT 0 CHECK (SoLuongTon >= 0),
    MoTa NVARCHAR(255)
);

-- 6. Bảng HoaDonBan: Lưu trữ thông tin giao dịch bán hàng.
CREATE TABLE HoaDonBan (
    MaHD CHAR(10) PRIMARY KEY,
    MaKH CHAR(10) FOREIGN KEY REFERENCES KhachHang(MaKH),
    MaNV CHAR(10) FOREIGN KEY REFERENCES NhanVien(MaNV),
    NgayLap DATETIME DEFAULT GETDATE(),
    TongTien DECIMAL(18, 2) DEFAULT 0 CHECK (TongTien >= 0)
);

-- 7. Bảng ChiTietHDB: Chi tiết các mặt hàng trong hóa đơn.
CREATE TABLE ChiTietHDB (
    MaHD CHAR(10) FOREIGN KEY REFERENCES HoaDonBan(MaHD),
    MaBanh CHAR(10) FOREIGN KEY REFERENCES BanhMi(MaBanh),
    SoLuong INT CHECK (SoLuong > 0),
    DonGia DECIMAL(18, 2) CHECK (DonGia > 0),
    ThanhTien AS (SoLuong * DonGia) PERSISTED, -- Cột tính toán tự động
    PRIMARY KEY (MaHD, MaBanh)
);

-- 8. Bảng NhaCungCap: Quản lý nguồn cung nguyên liệu/bánh.
CREATE TABLE NhaCungCap (
    MaNCC CHAR(10) PRIMARY KEY,
    TenNCC NVARCHAR(100) NOT NULL,
    SDT VARCHAR(15) UNIQUE,
    DiaChi NVARCHAR(200)
);

-- 9. Bảng PhieuNhap: Quản lý nhập kho.
CREATE TABLE PhieuNhap (
    MaPN CHAR(10) PRIMARY KEY,
    MaNCC CHAR(10) FOREIGN KEY REFERENCES NhaCungCap(MaNCC),
    MaNV CHAR(10) FOREIGN KEY REFERENCES NhanVien(MaNV),
    NgayNhap DATETIME DEFAULT GETDATE(),
    TongTienNhap DECIMAL(18, 2) DEFAULT 0
);

-- 10. Bảng ChiTietPN: Chi tiết hàng hóa nhập kho.
CREATE TABLE ChiTietPN (
    MaPN CHAR(10) FOREIGN KEY REFERENCES PhieuNhap(MaPN),
    MaBanh CHAR(10) FOREIGN KEY REFERENCES BanhMi(MaBanh),
    SoLuongNhap INT CHECK (SoLuongNhap > 0),
    GiaNhap DECIMAL(18, 2) CHECK (GiaNhap > 0),
    PRIMARY KEY (MaPN, MaBanh)
);
GO
--CHUONG 2
--TRIGGER Tự động hóa tính toán và toàn vẹn dữ liệu
CREATE TRIGGER Trg_CapNhatKhoVaDoanhThu
ON ChiTietHDB
AFTER INSERT, DELETE
AS
BEGIN
    -- Xử lý khi Insert (Bán hàng)
    IF EXISTS (SELECT * FROM inserted)
    BEGIN
        UPDATE BanhMi
        SET SoLuongTon = SoLuongTon - i.SoLuong
        FROM BanhMi bm JOIN inserted i ON bm.MaBanh = i.MaBanh;

        UPDATE HoaDonBan
        SET TongTien = TongTien + (SELECT SUM(ThanhTien) FROM inserted WHERE MaHD = HoaDonBan.MaHD)
        WHERE MaHD IN (SELECT MaHD FROM inserted);
    END

    -- Xử lý khi Delete (Hủy món)
    IF EXISTS (SELECT * FROM deleted)
    BEGIN
        UPDATE BanhMi
        SET SoLuongTon = SoLuongTon + d.SoLuong
        FROM BanhMi bm JOIN deleted d ON bm.MaBanh = d.MaBanh;

        UPDATE HoaDonBan
        SET TongTien = TongTien - (SELECT SUM(ThanhTien) FROM deleted WHERE MaHD = HoaDonBan.MaHD)
        WHERE MaHD IN (SELECT MaHD FROM deleted);
    END
END;
GO
--TRANSACTION& PROCEDURE Giao tác bán hàng an toàn
CREATE PROCEDURE Sp_ThemChiTietHoaDonAnToan
    @MaHD CHAR(10), 
    @MaBanh CHAR(10), 
    @SoLuong INT
AS
BEGIN
    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
    BEGIN TRAN;
    BEGIN TRY
        DECLARE @TonKho INT, @DonGia DECIMAL(18,2);
        
        -- Khóa độc quyền (XLOCK) để bảo vệ dữ liệu tồn kho khi đọc
        SELECT @TonKho = SoLuongTon, @DonGia = GiaBan 
        FROM BanhMi WITH (XLOCK) 
        WHERE MaBanh = @MaBanh;

        IF @TonKho < @SoLuong
            THROW 50001, N'Lỗi: Số lượng bánh trong kho không đủ!', 1;

        -- Thêm chi tiết hóa đơn (Trigger Trg_CapNhatKhoVaDoanhThu sẽ tự kích hoạt)
        INSERT INTO ChiTietHDB (MaHD, MaBanh, SoLuong, DonGia)
        VALUES (@MaHD, @MaBanh, @SoLuong, @DonGia);

        COMMIT TRAN;
    END TRY
    BEGIN CATCH
        ROLLBACK TRAN;
        DECLARE @Loi NVARCHAR(MAX) = ERROR_MESSAGE();
        RAISERROR(@Loi, 16, 1);
    END CATCH
END;
GO
--CURSOR Xét duyệt nâng hạng thẻ thành viên định kỳ
CREATE PROCEDURE Sp_XetDuyetKhachHangVIP
AS
BEGIN
    DECLARE @MaKH CHAR(10), @TongChiTieu DECIMAL(18,2);
    
    -- Bước 1: Định nghĩa Cursor
    DECLARE cur_KhachHang CURSOR FOR
        SELECT KhachHang.MaKH, ISNULL(SUM(TongTien), 0)
        FROM KhachHang LEFT JOIN HoaDonBan ON KhachHang.MaKH = HoaDonBan.MaKH
        GROUP BY KhachHang.MaKH;

    -- Bước 2: Mở Cursor
    OPEN cur_KhachHang;
    
    -- Bước 3: Đọc dòng đầu tiên
    FETCH NEXT FROM cur_KhachHang INTO @MaKH, @TongChiTieu;

    WHILE (@@FETCH_STATUS = 0)
    BEGIN
        IF @TongChiTieu > 1000000
        BEGIN
            UPDATE KhachHang 
            SET HangThanhVien = N'Vàng', DiemTichLuy = DiemTichLuy + 100 
            WHERE MaKH = @MaKH;
        END

        -- Đọc dòng tiếp theo
        FETCH NEXT FROM cur_KhachHang INTO @MaKH, @TongChiTieu;
    END;

    -- Bước 4 & 5: Đóng và hủy Cursor
    CLOSE cur_KhachHang;
    DEALLOCATE cur_KhachHang;
END;
GO
--FUNCTION Báo cáo thống kê kinh doanh
CREATE FUNCTION Fn_ThongKeDoanhThuThang (@Thang INT, @Nam INT)
RETURNS TABLE
AS
RETURN (
    SELECT 
        CAST(NgayLap AS DATE) AS NgayBan,
        COUNT(MaHD) AS SoDonHang,
        SUM(TongTien) AS TongDoanhThu
    FROM HoaDonBan
    WHERE MONTH(NgayLap) = @Thang AND YEAR(NgayLap) = @Nam
    GROUP BY CAST(NgayLap AS DATE)
);
GO
--PROCEDURE: Quản lý nhập kho với Transaction
CREATE PROCEDURE Sp_NhapKhoBanhMi
    @MaPN CHAR(10), @MaNCC CHAR(10), @MaNV CHAR(10), 
    @MaBanh CHAR(10), @SoLuong INT, @GiaNhap DECIMAL(18,2)
AS
BEGIN
    BEGIN TRAN;
    BEGIN TRY
        IF NOT EXISTS (SELECT 1 FROM PhieuNhap WHERE MaPN = @MaPN)
            INSERT INTO PhieuNhap (MaPN, MaNCC, MaNV) VALUES (@MaPN, @MaNCC, @MaNV);

        INSERT INTO ChiTietPN (MaPN, MaBanh, SoLuongNhap, GiaNhap) 
        VALUES (@MaPN, @MaBanh, @SoLuong, @GiaNhap);

        UPDATE PhieuNhap 
        SET TongTienNhap = TongTienNhap + (@SoLuong * @GiaNhap)
        WHERE MaPN = @MaPN;

        UPDATE BanhMi 
        SET SoLuongTon = SoLuongTon + @SoLuong 
        WHERE MaBanh = @MaBanh;

        COMMIT TRAN;
    END TRY
    BEGIN CATCH
        ROLLBACK TRAN;
    END CATCH
END;
GO

-- =======================================================
-- CHƯƠNG 2.5: CÁC TÍNH NĂNG MỞ RỘNG (VIEWS, FUNCTIONS, PROCEDURES, TRIGGERS)
-- =======================================================

-- 1. VIEW: Top 5 loại bánh mì bán chạy nhất
CREATE VIEW Vw_Top5BanhMiBanChay
AS
SELECT TOP 5 
    bm.MaBanh, 
    bm.TenBanh, 
    SUM(ct.SoLuong) AS TongSoLuongBan, 
    SUM(ct.ThanhTien) AS TongDoanhThuMangLai
FROM BanhMi bm
JOIN ChiTietHDB ct ON bm.MaBanh = ct.MaBanh
JOIN HoaDonBan hd ON ct.MaHD = hd.MaHD
GROUP BY bm.MaBanh, bm.TenBanh
ORDER BY TongSoLuongBan DESC;
GO

-- 2. VIEW: Thống kê doanh thu theo nhân viên trong tháng hiện tại
CREATE VIEW Vw_DoanhThuTheoNhanVien
AS
SELECT 
    nv.MaNV, 
    nv.TenNV, 
    COUNT(hd.MaHD) AS SoDonDaBan, 
    ISNULL(SUM(hd.TongTien), 0) AS TongDoanhThu
FROM NhanVien nv
LEFT JOIN HoaDonBan hd ON nv.MaNV = hd.MaNV AND MONTH(hd.NgayLap) = MONTH(GETDATE()) AND YEAR(hd.NgayLap) = YEAR(GETDATE())
GROUP BY nv.MaNV, nv.TenNV;
GO

-- 3. FUNCTION: Lấy lịch sử mua hàng của một khách hàng dựa vào Số Điện Thoại
CREATE FUNCTION Fn_LayLichSuMuaHangKH (@SDT VARCHAR(15))
RETURNS TABLE
AS
RETURN (
    SELECT 
        hd.MaHD, 
        hd.NgayLap, 
        bm.TenBanh, 
        ct.SoLuong, 
        ct.DonGia, 
        ct.ThanhTien
    FROM KhachHang kh
    JOIN HoaDonBan hd ON kh.MaKH = hd.MaKH
    JOIN ChiTietHDB ct ON hd.MaHD = ct.MaHD
    JOIN BanhMi bm ON ct.MaBanh = bm.MaBanh
    WHERE kh.SoDienThoai = @SDT
);
GO

-- 4. PROCEDURE: Thêm khách hàng mới an toàn (Kiểm tra trùng lặp)
CREATE PROCEDURE Sp_ThemKhachHangMoi
    @MaKH CHAR(10),
    @TenKH NVARCHAR(100),
    @SDT VARCHAR(15)
AS
BEGIN
    IF EXISTS (SELECT 1 FROM KhachHang WHERE SoDienThoai = @SDT)
    BEGIN
        PRINT N'Số điện thoại đã tồn tại trong hệ thống. Không thể thêm khách hàng!';
        RETURN;
    END
    
    IF EXISTS (SELECT 1 FROM KhachHang WHERE MaKH = @MaKH)
    BEGIN
        PRINT N'Mã khách hàng đã tồn tại!';
        RETURN;
    END

    INSERT INTO KhachHang (MaKH, TenKH, SoDienThoai, DiemTichLuy, HangThanhVien)
    VALUES (@MaKH, @TenKH, @SDT, 0, N'Đồng');
    
    PRINT N'Thêm khách hàng thành công!';
END;
GO

-- 5. TRIGGER: Không cho phép xóa nhân viên, chỉ được đổi trạng thái thành 'Nghỉ việc'
CREATE TRIGGER Trg_KhongChoXoaNhanVien
ON NhanVien
INSTEAD OF DELETE
AS
BEGIN
    UPDATE NhanVien
    SET TrangThai = N'Nghỉ việc'
    WHERE MaNV IN (SELECT MaNV FROM deleted);
    
    PRINT N'Không thể xóa nhân viên! Đã tự động chuyển trạng thái thành "Nghỉ việc".';
END;
GO

-- 6. PROCEDURE: Tạo Hóa Đơn Mới Nhanh (Chỉ tạo vỏ hóa đơn)
CREATE PROCEDURE Sp_TaoHoaDonMoi
    @MaHD CHAR(10),
    @MaKH CHAR(10),
    @MaNV CHAR(10)
AS
BEGIN
    BEGIN TRY
        INSERT INTO HoaDonBan(MaHD, MaKH, MaNV, NgayLap, TongTien)
        VALUES (@MaHD, @MaKH, @MaNV, GETDATE(), 0);
        PRINT N'Tạo hóa đơn mới thành công!';
    END TRY
    BEGIN CATCH
        PRINT N'Lỗi khi tạo hóa đơn: ' + ERROR_MESSAGE();
    END CATCH
END;
GO

-- CHƯƠNG 3: QUẢN TRỊ HỆ THỐNG
-- 1. Giải pháp quản trị người dùng và phân quyền (Cơ chế SQL Server Authentication)
-- Tạo tài khoản đăng nhập (Logins)

GO
CREATE LOGIN Login_QuanLy WITH PASSWORD = 'StrongPassword123@';
CREATE LOGIN Login_NhanVien WITH PASSWORD = 'UserPassword123@';
CREATE LOGIN Login_ThuKho WITH PASSWORD = 'StorePassword123@';

-- Tạo tài khoản người dùng trong CSDL (Users)
USE QuanLyBanBanhMi;
CREATE USER User_QuanLy FOR LOGIN Login_QuanLy;
CREATE USER User_NhanVien FOR LOGIN Login_NhanVien;
CREATE USER User_ThuKho FOR LOGIN Login_ThuKho;

-- Tạo nhóm quyền (Roles)
CREATE ROLE Role_BanHang;
CREATE ROLE Role_ThuKho;

-- Cấp quyền cho nhóm Role_BanHang
GRANT SELECT, INSERT ON HoaDonBan TO Role_BanHang;
GRANT SELECT, INSERT ON ChiTietHDB TO Role_BanHang;
GRANT EXECUTE ON Sp_ThemChiTietHoaDonAnToan TO Role_BanHang;
GRANT SELECT ON BanhMi TO Role_BanHang;
GRANT SELECT, INSERT, UPDATE ON KhachHang TO Role_BanHang;
GRANT EXECUTE ON Sp_ThemKhachHangMoi TO Role_BanHang;
GRANT EXECUTE ON Sp_TaoHoaDonMoi TO Role_BanHang;

-- Cấp quyền cho nhóm Role_ThuKho
GRANT SELECT, INSERT, UPDATE ON PhieuNhap TO Role_ThuKho;
GRANT SELECT, INSERT, UPDATE ON ChiTietPN TO Role_ThuKho;
GRANT EXECUTE ON Sp_NhapKhoBanhMi TO Role_ThuKho;
GRANT SELECT, UPDATE ON BanhMi TO Role_ThuKho;
GRANT SELECT ON NhaCungCap TO Role_ThuKho;

-- Cấp toàn quyền cho quản lý
ALTER ROLE db_owner ADD MEMBER User_QuanLy; 

-- Thêm User_NhanVien vào nhóm Role_BanHang
EXEC sp_addrolemember 'Role_BanHang', 'User_NhanVien';

-- Thêm User_ThuKho vào nhóm Role_ThuKho
EXEC sp_addrolemember 'Role_ThuKho', 'User_ThuKho';

-- Hủy quyền truy cập nếu nhân viên nghỉ việc (Thu hồi quyền)
 REVOKE SELECT ON HoaDonBan FROM Role_BanHang;
EXEC sp_droprolemember 'Role_BanHang', 'User_NhanVien';
--2. Thiết lập sao lưu (Backup) tự động định kỳ
-- 1. Khai báo biến đường dẫn
GO

DECLARE @DuongDanBackup NVARCHAR(500);

-- Gán giá trị đường dẫn
SET @DuongDanBackup = 'D:\Backup_DB_BanhMi\QuanLyBanBanhMi_' + FORMAT(GETDATE(), 'yyyyMMdd_HHmm') + '.bak';

-- Thực hiện lệnh Backup 
BACKUP DATABASE QuanLyBanBanhMi
TO DISK = @DuongDanBackup
WITH FORMAT, 
     MEDIANAME = 'CSDL_Backup_Device', 
     NAME = 'Ban Backup Full - QuanLyBanBanhMi',
     STATS = 10;
GO
USE QuanLyBanBanhMi;
GO

-- =======================================================
-- 1. THÊM DỮ LIỆU DANH MỤC & CHỨC VỤ (BẢNG ĐỘC LẬP)
-- =======================================================
INSERT INTO ChucVu (MaCV, TenCV, PhuCap) VALUES 
('CV01', N'Quản lý cửa hàng', 3000000),
('CV02', N'Tổ trưởng ca', 1500000),
('CV03', N'Thu ngân', 500000),
('CV04', N'Thợ làm bánh', 1000000),
('CV05', N'Nhân viên phục vụ', 300000),
('CV06', N'Nhân viên bảo vệ', 200000),
('CV07', N'Nhân viên vệ sinh', 150000),
('CV08', N'Quản lý kho', 1200000),
('CV09', N'Trợ lý quản lý', 1000000),
('CV10', N'Nhân viên Marketing', 800000),
('CV11', N'Nhân viên giao hàng 1', 300000),
('CV12', N'Nhân viên giao hàng 2', 300000),
('CV13', N'Kế toán viên', 600000),
('CV14', N'Chăm sóc khách hàng 1', 400000),
('CV15', N'Chăm sóc khách hàng 2', 400000),
('CV16', N'Kỹ thuật viên IT', 700000),
('CV17', N'Nhân viên đóng gói 1', 200000),
('CV18', N'Nhân viên đóng gói 2', 200000),
('CV19', N'Giám sát chất lượng', 900000),
('CV20', N'Thợ học việc', 100000);

INSERT INTO DanhMucBanh (MaDM, TenDM) VALUES 
('DM01', N'Bánh Mì Thịt Phổ Thông'),
('DM02', N'Bánh Mì Đặc Biệt'),
('DM03', N'Bánh Mì Chay'),
('DM04', N'Bánh Ngọt & Tráng Miệng'),
('DM05', N'Nước Giải Khát'),
('DM06', N'Bánh Mì Nướng'),
('DM07', N'Bánh Bao'),
('DM08', N'Bánh Mì Kẹp Xúc Xích'),
('DM09', N'Bánh Ngọt Truyền Thống'),
('DM10', N'Đồ Uống Lạnh'),
('DM11', N'Đồ Uống Nóng'),
('DM12', N'Bánh Tráng Miệng Pha Lê'),
('DM13', N'Bánh Mặn Ăn Sáng'),
('DM14', N'Bánh Quy Bơ'),
('DM15', N'Bánh Sinh Nhật Nhỏ'),
('DM16', N'Bánh Mì Burger'),
('DM17', N'Bánh Sandwich'),
('DM18', N'Bánh Sừng Bò Mặn'),
('DM19', N'Bánh Mì Ngũ Cốc'),
('DM20', N'Trà Trái Cây');

-- =======================================================
-- 2. THÊM DỮ LIỆU NHÂN VIÊN & KHÁCH HÀNG
-- =======================================================
-- Thêm nhân viên
INSERT INTO NhanVien (MaNV, TenNV, MaCV, NgayVaoLam, TrangThai) VALUES 
('NV01', N'Trần Đại Phát', 'CV01', '2022-01-15', N'Đang làm việc'),
('NV02', N'Nguyễn Thị Thu Hương', 'CV03', '2023-03-10', N'Đang làm việc'),
('NV03', N'Lê Minh Tuấn', 'CV04', '2022-06-20', N'Đang làm việc'),
('NV04', N'Phạm Gia Bảo', 'CV04', '2023-08-05', N'Đang làm việc'),
('NV05', N'Hoàng Yến Nhi', 'CV03', '2023-11-01', N'Đang làm việc'),
('NV06', N'Đặng Văn Sơn', 'CV05', '2024-01-10', N'Đang thử việc'),
('NV07', N'Nguyễn Thanh Tùng', 'CV06', '2023-01-15', N'Đang làm việc'),
('NV08', N'Trần Minh Hoàng', 'CV07', '2023-02-10', N'Đang làm việc'),
('NV09', N'Lê Thị Lan', 'CV08', '2022-05-20', N'Đang làm việc'),
('NV10', N'Phạm Bích Ngọc', 'CV09', '2021-08-05', N'Đang làm việc'),
('NV11', N'Hoàng Anh Dũng', 'CV10', '2023-10-01', N'Đang làm việc'),
('NV12', N'Đặng Phương Nam', 'CV11', '2024-02-10', N'Đang làm việc'),
('NV13', N'Bùi Văn Phúc', 'CV12', '2024-03-01', N'Đang làm việc'),
('NV14', N'Đỗ Mai Hương', 'CV13', '2022-09-15', N'Đang làm việc'),
('NV15', N'Ngô Tấn Tài', 'CV14', '2023-12-10', N'Đang làm việc'),
('NV16', N'Vũ Ngọc Cẩm', 'CV15', '2023-07-20', N'Đang làm việc'),
('NV17', N'Hồ Tấn Phát', 'CV16', '2022-11-05', N'Đang làm việc'),
('NV18', N'Lý Tiểu Long', 'CV17', '2024-01-01', N'Đang làm việc'),
('NV19', N'Châu Tinh Trì', 'CV18', '2024-02-15', N'Đang làm việc'),
('NV20', N'Trương Vô Kỵ', 'CV19', '2021-03-10', N'Đang làm việc'),
('NV21', N'Triệu Mẫn', 'CV20', '2024-04-05', N'Đang thử việc');


-- Thêm khách hàng (Điểm tích lũy đa dạng để test Cursor xét VIP)
INSERT INTO KhachHang (MaKH, TenKH, SoDienThoai, DiemTichLuy, HangThanhVien) VALUES 
('KH01', N'Vương Đình Khang', '0901111222', 150, N'Đồng'),
('KH02', N'Trương Mỹ Lan', '0988333444', 850, N'Bạc'),
('KH03', N'Lý Hải', '0933555666', 2200, N'Vàng'),
('KH04', N'Hồ Ngọc Hà', '0912777888', 50, N'Đồng'),
('KH05', N'Ngô Thanh Vân', '0944999000', 1200, N'Bạc'),
('KH06', N'Khách Vãng Lai', '0000000000', 0, N'Đồng'),
('KH07', N'Trần Hạo Nam', '0911222333', 100, N'Đồng'),
('KH08', N'Lê Gà Trống', '0922333444', 300, N'Bạc'),
('KH09', N'Nguyễn Vịt Bầu', '0933444555', 600, N'Bạc'),
('KH10', N'Phạm Chó Mực', '0944555666', 1500, N'Vàng'),
('KH11', N'Hoàng Mèo Mun', '0955666777', 20, N'Đồng'),
('KH12', N'Đặng Trâu Mộng', '0966777888', 1100, N'Bạc'),
('KH13', N'Bùi Lợn Cấn', '0977888999', 5, N'Đồng'),
('KH14', N'Đỗ Ngựa Ô', '0988999000', 55, N'Đồng'),
('KH15', N'Ngô Dê Xồm', '0999000111', 2500, N'Vàng'),
('KH16', N'Vũ Chuột Nhắt', '0900111222', 120, N'Đồng'),
('KH17', N'Hồ Khỉ Gió', '0911333555', 800, N'Bạc'),
('KH18', N'Lý Rắn Độc', '0922444666', 2100, N'Vàng'),
('KH19', N'Châu Sói Ca', '0933555777', 15, N'Đồng'),
('KH20', N'Trương Rồng Bay', '0944666888', 350, N'Bạc'),
('KH21', N'Triệu Cọp Cầm', '0955777999', 0, N'Đồng');

-- =======================================================
-- 3. THÊM DỮ LIỆU NHÀ CUNG CẤP & SẢN PHẨM BÁNH MÌ
-- =======================================================
INSERT INTO NhaCungCap (MaNCC, TenNCC, SDT, DiaChi) VALUES 
('NCC01', N'Lò Bánh Mì Hòa Phát', '0283123456', N'123 CMT8, Quận 10, TP.HCM'),
('NCC02', N'Công Ty Thực Phẩm Vissan', '0283999888', N'456 Nơ Trang Long, Bình Thạnh, TP.HCM'),
('NCC03', N'Vựa Rau Sạch Đà Lạt', '0977666555', N'Chợ Đầu Mối Thủ Đức'),
('NCC04', N'Đại Lý Nước Giải Khát Pepsi', '0909112233', N'KCN Tân Bình, TP.HCM'),
('NCC05', N'Nhà Phân Phối Bột Mì ABC', '0281112222', N'Quận 1, TP.HCM'),
('NCC06', N'Lò Sấy Trái Cây Miền Tây', '0282223333', N'Quận 2, TP.HCM'),
('NCC07', N'Trại Gà Ba Huân', '0283334444', N'Quận 3, TP.HCM'),
('NCC08', N'Đại Lý Sữa Cô Gái Hà Lan', '0284445555', N'Quận 4, TP.HCM'),
('NCC09', N'Vựa Rau Củ Quả Chợ Lớn', '0285556666', N'Quận 5, TP.HCM'),
('NCC10', N'Công Ty Nước Giải Khát Tân Hiệp Phát', '0286667777', N'Quận 6, TP.HCM'),
('NCC11', N'Cơ Sở Sản Xuất Bơ Sữa', '0287778888', N'Quận 7, TP.HCM'),
('NCC12', N'Đại Lý Đường Biên Hòa', '0288889999', N'Quận 8, TP.HCM'),
('NCC13', N'Nhà Máy Sản Xuất Bao Bì', '0289990000', N'Quận 9, TP.HCM'),
('NCC14', N'Lò Bánh Tươi Sài Gòn', '0280001111', N'Quận 10, TP.HCM'),
('NCC15', N'Đại Lý Men Nấm', '0281231234', N'Quận 11, TP.HCM'),
('NCC16', N'Công Ty Cà Phê Trung Nguyên', '0282342345', N'Quận 12, TP.HCM'),
('NCC17', N'Nhà Kho Trà Sâm Bí Đao', '0283453456', N'Tân Bình, TP.HCM'),
('NCC18', N'Trại Bò Sữa Củ Chi', '0284564567', N'Củ Chi, TP.HCM'),
('NCC19', N'Nhà Máy Nước Mắm Phú Quốc', '0285675678', N'Phú Nhuận, TP.HCM'),
('NCC20', N'Đại Lý Tương Ớt Chinsu', '0286786789', N'Gò Vấp, TP.HCM');

-- Khởi tạo bánh mì với số lượng tồn kho ban đầu khá lớn để test bán hàng không bị lỗi
INSERT INTO BanhMi (MaBanh, TenBanh, MaDM, GiaBan, SoLuongTon, MoTa) VALUES 
('BM01', N'Bánh Mì Thịt Nguội', 'DM01', 20000, 200, N'Pate, thịt nguội, chả lụa, bơ'),
('BM02', N'Bánh Mì Heo Quay', 'DM01', 25000, 150, N'Heo quay giòn da, nước sốt đậm đà'),
('BM03', N'Bánh Mì Xíu Mại Trứng Muối', 'DM02', 35000, 100, N'Xíu mại nhà làm, trứng muối nguyên quả'),
('BM04', N'Bánh Mì Gà Xé Sợi', 'DM01', 22000, 180, N'Gà xé cay nhẹ, sốt mayonnaise'),
('BM05', N'Bánh Mì Chả Cá Nha Trang', 'DM01', 20000, 120, N'Chả cá chiên, rau răm, tương ớt'),
('BM06', N'Bánh Mì Bì Chay', 'DM03', 15000, 80, N'Bì chay, nước mắm chay, đồ chua'),
('BM07', N'Bánh Mì Chả Nấm', 'DM03', 18000, 90, N'Chả nấm, xì dầu, rau ngò'),
('BM08', N'Bánh Cua Phô Mai', 'DM04', 28000, 50, N'Bánh sừng trâu nhân phô mai tan chảy'),
('NU01', N'Bánh Mì Cà Phê Sữa', 'DM05', 18000, 300, N'Bánh mì nướng giòn vị cà phê sữa'),
('NU02', N'Bánh Mì Que Tứ Xuyên', 'DM05', 12000, 500, N'Bánh mì que nhỏ giòn rụm kẹp pate'),
('BM09', N'Bánh Mì Bao Chỉ', 'DM07', 15000, 100, N'Bánh mì bao nhân đậu xanh dừa'),
('BM10', N'Bánh Mì Hotdog', 'DM08', 25000, 150, N'Hotdog xúc xích phô mai'),
('BM11', N'Bánh Mì Sừng Bò Bơ Tỏi', 'DM18', 30000, 120, N'Bánh mì nướng bơ tỏi thơm lừng'),
('BM12', N'Bánh Mì Sandwich Jambon', 'DM17', 22000, 80, N'Sandwich kẹp dăm bông và xà lách'),
('BM13', N'Bánh Mì Kẹp Nem Nướng', 'DM01', 25000, 90, N'Bánh mì kẹp nem nướng Ninh Hòa'),
('BM14', N'Bánh Mì Burger Bò', 'DM16', 45000, 50, N'Burger bò phô mai kiểu Mỹ'),
('BM15', N'Bánh Mì Sinh Nhật Matcha', 'DM15', 150000, 10, N'Bánh mì cốt trà xanh mềm mịn'),
('BM16', N'Bánh Mì Quy Socola', 'DM14', 35000, 200, N'Bánh mì quy vụn socola giòn tan'),
('NU03', N'Bánh Mì Trà Sữa', 'DM10', 25000, 150, N'Bánh mì nhân kem trà sữa trân châu'),
('NU04', N'Bánh Mì Đào Cam Sả', 'DM20', 28000, 100, N'Bánh mì nhân mứt đào cam sả');

-- =======================================================
-- 4. THÊM DỮ LIỆU HÓA ĐƠN & CHI TIẾT (KÍCH HOẠT TRIGGER)
-- LƯU Ý: Khi Insert ChiTietHDB, Trigger sẽ tự trừ SoLuongTon và cộng TongTien
-- =======================================================
-- Tạo các vỏ hóa đơn rỗng tiền (Tháng 1, Tháng 2, Tháng 3 năm 2024 để test thống kê)
INSERT INTO HoaDonBan (MaHD, MaKH, MaNV, NgayLap, TongTien) VALUES 
('HD2401_01', 'KH01', 'NV02', '2024-01-15 08:30:00', 0),
('HD2401_02', 'KH02', 'NV02', '2024-01-20 12:15:00', 0),
('HD2402_01', 'KH03', 'NV05', '2024-02-14 18:45:00', 0),
('HD2402_02', 'KH04', 'NV05', '2024-02-28 07:10:00', 0),
('HD2403_01', 'KH05', 'NV02', '2024-03-08 09:20:00', 0),
('HD2403_02', 'KH06', 'NV02', '2024-03-15 13:05:00', 0),
('HD2404_01', 'KH03', 'NV05', '2024-04-01 11:30:00', 0),
('HD2405_01', 'KH07', 'NV02', '2026-05-01 08:30:00', 0),
('HD2405_02', 'KH08', 'NV05', '2026-05-02 12:15:00', 0),
('HD2405_03', 'KH09', 'NV02', '2026-05-03 18:45:00', 0),
('HD2405_04', 'KH10', 'NV05', '2026-05-04 07:10:00', 0),
('HD2405_05', 'KH11', 'NV02', '2026-05-05 09:20:00', 0),
('HD2405_06', 'KH12', 'NV05', '2026-05-06 13:05:00', 0),
('HD2405_07', 'KH13', 'NV02', '2026-05-07 11:30:00', 0),
('HD2405_08', 'KH14', 'NV05', '2026-05-08 08:30:00', 0),
('HD2405_09', 'KH15', 'NV02', '2026-05-09 12:15:00', 0),
('HD2405_10', 'KH16', 'NV05', '2026-05-10 18:45:00', 0),
('HD2405_11', 'KH17', 'NV02', '2026-05-11 07:10:00', 0),
('HD2405_12', 'KH18', 'NV05', '2026-05-12 09:20:00', 0),
('HD2405_13', 'KH19', 'NV02', '2026-05-13 13:05:00', 0),
('HD2405_14', 'KH20', 'NV05', '2026-05-14 11:30:00', 0),
('HD2405_15', 'KH21', 'NV02', '2026-05-15 08:30:00', 0);
-- Thêm chi tiết hóa đơn (Trigger Trg_CapNhatKhoVaDoanhThu bắt đầu chạy ngầm ở đây)
INSERT INTO ChiTietHDB (MaHD, MaBanh, SoLuong, DonGia) VALUES 
('HD2401_01', 'BM01', 2, 20000),
('HD2401_01', 'NU01', 2, 18000),
('HD2401_02', 'BM03', 5, 35000),
('HD2401_02', 'NU02', 5, 12000),
('HD2402_01', 'BM02', 10, 25000),
('HD2402_02', 'BM06', 3, 15000),
('HD2403_01', 'BM08', 4, 28000),
('HD2403_01', 'NU01', 4, 18000),
('HD2403_02', 'BM04', 1, 22000),
('HD2404_01', 'BM03', 20, 35000), -- Đơn hàng VIP mua số lượng lớn
('HD2405_01', 'BM09', 2, 15000),
('HD2405_01', 'NU03', 1, 25000),
('HD2405_02', 'BM10', 3, 25000),
('HD2405_03', 'BM11', 4, 30000),
('HD2405_04', 'BM12', 1, 22000),
('HD2405_05', 'BM13', 2, 25000),
('HD2405_06', 'BM14', 1, 45000),
('HD2405_07', 'BM15', 1, 150000),
('HD2405_08', 'BM16', 5, 35000),
('HD2405_09', 'BM01', 2, 20000),
('HD2405_10', 'BM02', 3, 25000),
('HD2405_11', 'BM03', 1, 35000),
('HD2405_12', 'BM04', 4, 22000),
('HD2405_13', 'BM05', 2, 20000),
('HD2405_14', 'BM06', 3, 15000),
('HD2405_15', 'NU04', 5, 28000);
-- =======================================================
-- 5. THÊM DỮ LIỆU NHẬP KHO
-- =======================================================
INSERT INTO PhieuNhap (MaPN, MaNCC, MaNV, NgayNhap, TongTienNhap) VALUES 
('PN24_001', 'NCC01', 'NV01', '2024-01-10 06:00:00', 0),
('PN24_002', 'NCC02', 'NV01', '2024-02-05 06:30:00', 0),
('PN24_003', 'NCC04', 'NV01', '2024-03-01 07:00:00', 0),
('PN24_004', 'NCC05', 'NV01', '2024-04-01 06:00:00', 0),
('PN24_005', 'NCC06', 'NV01', '2024-04-02 06:30:00', 0),
('PN24_006', 'NCC07', 'NV01', '2024-04-03 07:00:00', 0),
('PN24_007', 'NCC08', 'NV01', '2024-04-04 06:00:00', 0),
('PN24_008', 'NCC09', 'NV01', '2024-04-05 06:30:00', 0),
('PN24_009', 'NCC10', 'NV01', '2024-04-06 07:00:00', 0),
('PN24_010', 'NCC11', 'NV01', '2024-04-07 06:00:00', 0),
('PN24_011', 'NCC12', 'NV01', '2024-04-08 06:30:00', 0),
('PN24_012', 'NCC13', 'NV01', '2024-04-09 07:00:00', 0),
('PN24_013', 'NCC14', 'NV01', '2024-04-10 06:00:00', 0),
('PN24_014', 'NCC15', 'NV01', '2024-04-11 06:30:00', 0),
('PN24_015', 'NCC16', 'NV01', '2024-04-12 07:00:00', 0),
('PN24_016', 'NCC17', 'NV01', '2024-04-13 06:00:00', 0),
('PN24_017', 'NCC18', 'NV01', '2024-04-14 06:30:00', 0),
('PN24_018', 'NCC19', 'NV01', '2024-04-15 07:00:00', 0),
('PN24_019', 'NCC20', 'NV01', '2024-04-16 06:00:00', 0),
('PN24_020', 'NCC01', 'NV01', '2024-04-17 06:30:00', 0);
-- Thêm chi tiết phiếu nhập (Cập nhật tổng tiền nhập thủ công hoặc dùng Procedure)
INSERT INTO ChiTietPN (MaPN, MaBanh, SoLuongNhap, GiaNhap) VALUES 
('PN24_001', 'BM01', 100, 12000),
('PN24_001', 'BM02', 100, 15000),
('PN24_002', 'BM03', 50, 25000),
('PN24_003', 'NU02', 200, 8000),
('PN24_004', 'BM09', 50, 10000),
('PN24_005', 'BM10', 60, 18000),
('PN24_006', 'BM11', 40, 22000),
('PN24_007', 'BM12', 70, 15000),
('PN24_008', 'BM13', 80, 17000),
('PN24_009', 'BM14', 30, 30000),
('PN24_010', 'BM15', 5, 100000),
('PN24_011', 'BM16', 100, 25000),
('PN24_012', 'NU03', 80, 18000),
('PN24_013', 'NU04', 90, 20000),
('PN24_014', 'BM01', 50, 12000),
('PN24_015', 'BM02', 40, 15000),
('PN24_016', 'BM03', 30, 25000),
('PN24_017', 'BM04', 60, 15000),
('PN24_018', 'BM05', 70, 14000),
('PN24_019', 'BM06', 50, 10000),
('PN24_020', 'BM07', 40, 12000);

-- Cập nhật tổng tiền cho các phiếu nhập vừa tạo
UPDATE PhieuNhap 
SET TongTienNhap = (SELECT SUM(SoLuongNhap * GiaNhap) FROM ChiTietPN WHERE ChiTietPN.MaPN = PhieuNhap.MaPN);
GO
