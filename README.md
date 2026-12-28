# Hệ Thống Quản Lý Bán Bánh Mì (SQL Server RBAC + C# WPF MVVM)

Đồ án học phần **Hệ Quản Trị Cơ Sở Dữ Liệu (Nhóm 14)** — HUIT.

## Nâng cấp v2 (Chuẩn kỹ sư & Ràng buộc chặt)
- Kiểm tra giới hạn cột SQL (`CHAR(10)`, `NVARCHAR(100/255)`), trùng khóa chính, giá bán/nhập > 0 và **Regex SĐT Việt Nam (`^0\d{9,10}$`)**.
- Kiểm tra tồn kho thực tế trước khi gọi `Sp_ThemChiTietHoaDonAnToan`, cảnh báo khi tồn kho sau bán `<= 5`, bán số lượng lớn `> 50`, nhập kho `>= 10M₫` hoặc biến động giá `> 50%`.
- Bọc toàn bộ `SqlCommand`/`SqlDataReader` bằng `using`, bỏ `catch {}` im lặng.
- Giao diện sidebar mới: Obsidian Espresso (`#141923`) + Bakery Amber (`#F59E0B`) + Emerald/Rose.