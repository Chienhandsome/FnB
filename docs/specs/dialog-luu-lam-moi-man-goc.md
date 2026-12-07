# Dialog sửa: Lưu xong, màn gốc làm mới ngay

- Trạng thái: **ĐÃ DUYỆT** (Chiến đồng ý kế hoạch trong chat 07/12/2026; loại nhẹ theo workflow-agy §10.1: chỉ đổi thời điểm làm mới màn hình, không ghi/tính tiền, giá, kho, công nợ)
- Loại: nhẹ. Selftest: **không chạy** trừ khi Chiến bảo (Chiến 07/12); kiểm bằng build và đọc diff.
- Mẫu đã có trên `main` (commit `027c3fc`): `ThemedDialog.Saved`/`RaiseSaved()`, `ProductEditDialog`, `ProductGroupEditDialog`, `CatalogView.ShowProductDialog`/`ShowGroupDialog`. Đọc các chỗ đó trước, làm y hệt.

## Lỗi

Dialog sửa có nút "Lưu" (`SaveStay`) và "Lưu & Mới" giữ dialog mở. Màn gốc chỉ làm mới sau khi `ShowDialog` trả về, và nhiều chỗ viết
`if (dlg.ShowDialog(this) != DialogResult.OK) return; Reload();` nên đóng bằng Thoát (Cancel) thì không bao giờ làm mới.

## Yêu cầu

1. Mỗi dialog sửa (lớp dẫn xuất `ThemedDialog`) gọi `RaiseSaved()` **một lần mỗi khi ghi DB thành công**, đặt ở hàm lưu dùng chung (`DoSave`/`Save`) mà cả Lưu, Lưu & Mới, Lưu & thoát đều đi qua, sau khi `SavedId` và trạng thái dialog đã cập nhật. Không gọi ở nhánh lỗi/cảnh báo/không đổi gì.
2. Mọi chỗ mở dialog đó đăng ký `dlg.Saved += ...` gọi đúng hàm làm mới sẵn có của màn (giữ chọn dòng/nút cây như cũ, dùng `dlg.SavedId`).
3. Sau `ShowDialog` chỉ làm mới thêm khi `dlg.Deleted` (hoặc việc khác đã có mà `Saved` không phủ: xem từng dialog). Không để một lần lưu gây hai lần tải lại.
4. Gỡ kiểu thoát sớm `!= DialogResult.OK → return` chặn việc làm mới; nếu sau đó còn việc chỉ làm khi OK (thông báo, mở màn khác) thì giữ nguyên việc đó.
5. Nhiều chỗ mở cùng một loại dialog thì gom vào một hàm `Show<Tên>Dialog(...)` như mẫu.
6. Hành vi khác giữ nguyên: nút Trước/Sau, hỏi lưu khi đóng, Xóa, phím tắt, `DialogResult`. Không đổi SQL, repository, service, schema, theme.
7. Dialog chỉ có nút "Lưu" đóng hẳn (đặt `DialogResult.OK`) vẫn đúng như cũ; chỉ thêm `Saved` nếu màn gốc đang đọc dữ liệu theo cách khác sau khi đóng thì ghi vào AGY-NOTES.md thay vì tự đổi.
8. Dialog được mở từ màn không phải danh mục (màn phiếu, `IScreenPreview`, mở trong tab) kiểm kỹ: `Saved` có thể bắn khi màn gốc đang bận; handler phải an toàn (không `Reload` đệ quy, không đụng control đã dispose).

## Đợt 1 — danh mục (`CatalogView*.cs`, `ScreenFactory`, màn cùng loại)

Khách hàng, Nhóm khách hàng, Nhân viên, Thư mục nhân viên, Nhà cung cấp, Nhóm NCC, Voucher, Nhóm voucher, Thẻ trả trước, Nhóm thẻ,
Wifi, Nhóm wifi, Kho, Cửa hàng, Ca làm, Thưởng/Phạt, Phiếu sửa chữa/báo hỏng, Khu vực, Phòng/Bàn, Tài khoản ngân hàng, Lý do thu chi,
Khuyến mãi, Người dùng (UserEdit). Đã xong ở mẫu: Mặt hàng, Nhóm mặt hàng.

## Đợt 2 — phiếu và màn khác

Phiếu nhập hàng (`PurchaseEditDialog`), Báo giá (`QuoteEditDialog`), Phiếu kho (`StockDocumentEditDialog`), Kiểm kho (`StockTakeEditDialog`),
Đặt phòng (`BookingEditDialog`, `BookingMethodEditDialog`; cả mở từ lịch và danh sách), Điểm tích lũy (`LoyaltyPointDialog`), Phiếu thu (`PhieuThuDialog`).
Các dialog này đụng phiếu có tiền/kho: **chỉ thêm `RaiseSaved()` và đăng ký `Saved`**, tuyệt đối không sửa logic tính, lưu hay kiểm tra.

## Tiêu chí nghiệm thu

| # | Tiêu chí | Cách kiểm |
|---|---|---|
| 1 | Build `Kazuko_FnB.slnx` Debug: 0 lỗi, không cảnh báo mới | MSBuild |
| 2 | Mỗi dialog trong danh sách: `RaiseSaved()` đúng một chỗ, sau ghi DB thành công | đọc diff |
| 3 | Mỗi chỗ mở dialog đó: có `Saved`, không còn `!= OK → return` chặn làm mới | đọc diff + grep `ShowDialog` |
| 4 | Không file `.cs` nào vượt 500 dòng do thay đổi; không đụng SQL/repository/service | đọc diff |
| 5 | Chiến bấm thử: sửa, Lưu → màn gốc đổi ngay; Lưu & Mới; Lưu rồi Thoát; Xóa; Trước/Sau | tay |
