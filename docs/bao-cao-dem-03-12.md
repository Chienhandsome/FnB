# Báo cáo vòng lặp đêm 02 → 03/12/2026 (23:53 – 02:05)

## Đã lên `main` (chưa ai bấm thử tay)
| Chức năng | Commit | Issue | Selftest |
|---|---|---|---|
| Ghi chú nhanh | `f5d3851` | #75 | 1702/3 → 1712/0 |
| Nhập Excel vào đơn đặt hàng | `99f43c7` | #76 | 1712/0 → 1720/0 |
| Thêm nhanh mặt hàng từ Excel | `851f2c8` | #77 | 1719/1 → 1734/0 |

Code do agy viết; Claude đọc hết diff, build và selftest. Muốn gỡ chức năng nào thì bảo revert commit đó.

## Cần bạn xem trước khi dùng ở quán
- **Thêm nhanh mặt hàng:** tên khác dấu ("Cà phê" / "Ca phe") là hai mặt hàng, giống hộp thêm tay; mặt hàng pha chế/combo nhập được mà không có định lượng; cột Trạng thái bị cắt chữ.
- **Nhập Excel đặt hàng:** bật "Sử dụng mã hàng" thì file từ Xuất excel không có cột Mã hàng, không nhập lại ngay được.
- **Ghi chú:** xóa ghi chú cuối cùng thì còn "0/0"; đường kẻ ngang là 40 dấu "-".

## Chưa làm
- **In danh sách** (đã duyệt): cần tách `docs/specs/in-danh-sach.md` và đưa lên `main`; push docs cần bạn cho phép.
- **ST4b** (thay `DateTimePicker`) và **ST5+**: để lại có chủ ý. ST4b đụng nhiều chỗ và cần bạn duyệt ảnh; ST3 bạn đang hoãn.
- Cập nhật nhanh (excel), Import định lượng: chưa đủ thông tin. App gốc còn dùng thử khoảng 5 ngày.

## Docs chưa commit
`docs/hieu-qua.md`, `docs/briefs/ghi-chu-nhanh.md`, `nhap-excel-dat-hang.md`, `them-nhanh-mat-hang.md`, file này. Trạng thái trong spec và `QUEUE.md` chưa cập nhật.

## Bấm thử (trên bản sao CSDL)
1. Nút Ghi chú: gõ, định dạng, chuyển trang, đóng mở lại, xóa.
2. Khách đặt hàng → Nhập từ excel với file thật.
3. Danh mục mặt hàng → Thêm excel: xuất mẫu, điền, nhập, thử dòng lỗi và nhóm mới.
