# Hệ Thống Quản Lý Bán Bánh Mì (SQL Server RBAC + WPF MVVM)

Đồ án học phần **Hệ Quản Trị Cơ Sở Dữ Liệu** — Khoa Công nghệ Thông tin, Trường Đại học Công Thương TP.HCM (HUIT).

## Thành viên thực hiện (Nhóm 14)
- **Dương Thành Phát** (2001240353)
- **Cao Tấn Phát** (2001240352)
- **Lê Tấn Phát** (2001240356)

## Điểm nổi bật
- Thiết kế CSDL chuẩn hóa trong `QLBANBANHMI.sql` với đầy đủ khóa chính, khóa ngoại và ràng buộc `CHECK`/`UNIQUE`.
- Xử lý nghiệp vụ tại tầng CSDL: **Stored Procedures, Triggers, Functions, Views**.
- Bảo mật & phân quyền 3 tầng theo vai trò (**RBAC** trong SQL Server): Quản lý, `Role_BanHang`, `Role_ThuKho`.
- Ứng dụng Desktop **C# WPF theo mô hình MVVM**: bán hàng, nhập kho, quản lý khách hàng, thống kê doanh thu.

## Công nghệ sử dụng
- SQL Server (T-SQL, RBAC, Triggers, Stored Procedures), C#, WPF MVVM

> Lưu ý: Các tài khoản `Login_QuanLy`, `Login_NhanVien`, `Login_ThuKho` trong file SQL chỉ là dữ liệu demo phục vụ học phần.