# Brief: dialog sửa lưu xong, màn gốc làm mới ngay

Lỗi (Chiến báo 07/12): bấm "Lưu" (SaveStay, dialog vẫn mở) thì lưới phía sau không đổi, đóng dialog mới đổi.
Nguyên nhân: màn gốc chỉ refresh sau `ShowDialog` trả về.

## Đã làm (mẫu: Mặt hàng) — base fb632a1, chưa commit
- `ThemedDialog`: thêm `event Saved` + `protected RaiseSaved()`.
- `ProductEditDialog.DoSave`: gọi `RaiseSaved()` cuối nhánh lưu thành công (sau khi đã cập nhật `SavedId`).
- `CatalogView`: gom 2 chỗ mở dialog (thêm/sửa) vào `ShowProductDialog`; `dlg.Saved += RefreshProductAndSelect(dlg.SavedId)`;
  sau `ShowDialog` chỉ refresh thêm khi `dlg.Deleted` (tránh Reload hai lần).
- Build solution Debug: qua, không lỗi. Chưa test tay.

## Bài học từ lần test đầu (07/12)
Chiến test ở **Nhóm mặt hàng** (ProductGroupEditDialog), không phải Mặt hàng. Màn gốc kiểu `if (ShowDialog != OK) return; Reload();`
→ "Lưu" không set DialogResult nên Thoát = Cancel = không bao giờ reload (nặng hơn lỗi gốc). Đã vá: `RaiseSaved()` trong `DoSave`,
`CatalogView.ShowGroupDialog` đăng ký `Saved` → `Reload(); SelectTreeNode(dlg.SavedId)`.
Khi làm hàng loạt: với MỖI dialog phải đọc đoạn mở dialog ở màn gốc, tìm mẫu `!= DialogResult.OK` → return sớm.

## Công thức cho ~30 dialog còn lại (agy)
1. Trong hàm lưu dùng chung của dialog (SaveStay/SaveAndClose đều đi qua), gọi `RaiseSaved()` ngay sau khi ghi DB OK và `SavedId` đã gán; không gọi ở nhánh lỗi.
2. Mỗi chỗ gọi `ShowDialog` của dialog đó: đăng ký `Saved` → hàm refresh sẵn có của màn; sau đóng chỉ refresh khi `Deleted`. Nhiều chỗ mở cùng loại dialog thì gom một helper.
3. Dialog chỉ có "Lưu" đóng luôn (BookingMethod, PayrollCreate, UserEdit...) kiểm riêng, có thể không cần.
4. Phiếu (Purchase/Quote/StockDocument/StockTake/Booking): kiểm màn gốc là list view khác, `Saved` phải gọi hàm tải lại list đó.

## Lưu ý build
- Build solution `Kazuko_FnB.slnx` Debug (không truyền Platform=x86: csproj lẻ không có cấu hình x86, slnx báo Debug|x86 invalid).
- Tắt app đang chạy trước (MSB3021).

## Chưa kiểm
Mở Mặt hàng → sửa → Lưu → xem lưới ngay; Lưu mới (thêm); Lưu rồi Xóa; nút trước/sau.
