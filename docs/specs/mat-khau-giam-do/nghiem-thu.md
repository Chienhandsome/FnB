# Nghiệm thu

## 1. Tiêu chí

- [ ] Cấu hình tắt: giảm, xóa, đặt số lượng, chuyển món không hiện hộp mật khẩu.
- [ ] Bật, nhập đúng: cả 5 thao tác ở nghiep-vu §1 làm được ở Sử dụng dịch vụ.
- [ ] Bật, nhập sai: hiện câu báo, hộp còn mở, bill không đổi. Bấm Thoát: bill không đổi.
- [ ] Mật khẩu "Ab 1": "ab 1" và "Ab1" bị từ chối.
- [ ] Gọi Services không kèm hoặc sai mật khẩu: không ghi DB.
- [ ] Đặt số lượng lớn hơn, nút `+`, Trả đồ: không hỏi.
- [ ] Chuyển món khi bật: có hỏi; sai thì cả hai bill không đổi.
- [ ] Admin cũng bị hỏi. Người thiếu quyền `XoaGiamMon` vẫn phải đăng nhập lại.
- [ ] Bật, `ChoPhepThayDoiHoaDonSauKhiInTamTinh` = 0, phiếu đã in tạm tính, không có quyền riêng: Xóa được sau khi nhập đúng; `−` và Đặt số lượng vẫn bị chặn (theo H2).
- [ ] Món đã in bếp: nhập đúng mật khẩu vẫn không xóa được.
- [ ] Quản lý bán hàng: `−`, Đặt số lượng nhỏ hơn, Xóa hỏi mật khẩu; Lưu không hỏi lại.
- [ ] Màn Cấu hình che ô mật khẩu; lưu và đọc lại đúng giá trị.
- [ ] Hộp vừa màn hình ở 100% và 125%; đổi bảng màu thì đổi theo.

## 2. Kế hoạch

1. Services: `SystemConfig.PasswordGiamDo`; file mới `TableService.ReducePassword.cs` (so mật khẩu); `ReduceLineQty`, `SetLineQty`, `DeleteLine`, `TransferItem` nhận thêm mật khẩu và kiểm lại; `DeleteLine` bỏ chặn in tạm tính khi bật mật khẩu.
2. UI: file mới `Dialogs/ReducePasswordDialog.cs`; sửa `ServiceOrderView.Actions.cs`, `ServiceOrderView.Transfer.cs`, `SalesManageView.EditLines.cs`.
3. `ConfigDialog.cs`: che ô `PasswordGiamDo`.
4. Selftest: sửa các ca đang đòi "chặn giảm", thêm ca theo §1.
5. Sửa [su-dung-dich-vu.md](../su-dung-dich-vu.md) (P9, §3.5, nghiệm thu) trỏ về spec này; ghi brief.

Không migration. Mỗi file `.cs` giữ dưới 500 dòng (`TableService.Lines.cs` đang 480). Kiểm bằng build; selftest hỏi trước khi chạy.

## 3. Câu hỏi đã chốt (05/12/2026: Chiến chọn cả ba đề xuất)

**H1. Bật cấu hình nhưng chưa đặt mật khẩu thì sao?**
Ví dụ: quán tích "Giảm đồ, xóa đồ nhập mật khẩu" mà để ô Mật khẩu trống. App gốc: hộp hiện, để trống bấm Chấp nhận là xóa được.
Đề xuất: giữ như gốc (quyền "Xóa giảm món" vẫn kiểm). Phương án khác: chặn và báo "chưa đặt mật khẩu".

**H2. Phiếu đã in tạm tính, bật mật khẩu, có cho Xóa món không?**
Ví dụ: in tạm tính xong khách trả 1 ly, quán không cho sửa sau khi in. App gốc: nhập đúng mật khẩu thì **Xóa** cả dòng được, nhưng bấm `−` vẫn bị chặn.
Đề xuất: giữ như gốc. Phương án khác: chặn cả Xóa.

**H3. Có giữ mật khẩu dạng chữ thường không?** (thay đề xuất P9 cũ)
Mã gốc so thẳng chuỗi lưu trong DB. Băm mật khẩu thì app gốc dùng chung DB sẽ không đọc được.
Đề xuất: giữ như gốc, bỏ P9. Hệ quả: ai mở được file DB thì đọc được mật khẩu.

## 4. Rủi ro

- Chưa mở app gốc chạy thử; mọi luật lấy từ mã form. Chỗ dễ lệch nhất là H2.
