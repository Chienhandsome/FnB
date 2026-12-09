# Nghiệm thu, kế hoạch, rủi ro — HĐĐT tự động

Quay lại [`index.md`](index.md). Kiểm bằng nhà cung cấp **Giả lập** (`--hddt-gia-lap`, mã số thuế người mua quyết định kết quả: [`../hoa-don-dien-tu/nha-cung-cap.md`](../hoa-don-dien-tu/nha-cung-cap.md) §2).

## 1. Acceptance criteria

- [ ] AC1. File HĐĐT cũ mở lên tự thêm `CHEDO`, `MOCTUDONG`, bảng `HDDT_TUDONG`; mọi kết nối cũ đọc ra Thủ công. `DATA.FDB` không đổi (đếm bản ghi trước/sau).
- [ ] AC2. Không admin: không đổi được chế độ. Admin: Tự động mờ khi chưa Đang dùng / nhà cung cấp chưa hỗ trợ; bật lần đầu có hộp xác nhận; bỏ Đang dùng thì về Thủ công.
- [ ] AC3. Chế độ Thủ công: thanh toán bill không tạo dòng `HDDT_TUDONG`, không gọi nhà cung cấp (y như hiện nay).
- [ ] AC4. Tự động, Khách lẻ: thanh toán ở máy quầy → trong vòng vài giây có HĐĐT Thành công, tổng = `TONGCONG`; hộp thanh toán đóng ngay, không chờ.
- [ ] AC5. Tự động: bill thanh toán từ điện thoại (Order từ xa) cũng được tự xuất.
- [ ] AC6. Bill thanh toán trước `MOCTUDONG` không vào hàng đợi; bill của cửa hàng ở chế độ Thủ công không vào hàng đợi.
- [ ] AC7. Khách có MST thiếu địa chỉ: không gọi nhà cung cấp; Cần xuất tay với lý do người mua.
- [ ] AC8. Giả lập MST `0000000002` (Chưa rõ, tra lại thấy có): không gửi lại; lần Kiểm tra lại tự động cập nhật Thành công; chỉ **một** hóa đơn phía nhà cung cấp.
- [ ] AC9. Giả lập MST `0000000003` (Chưa rõ, tra lại không có): sau Kiểm tra lại tự xuất lại với khóa `-2`; không bao giờ có hai dòng giữ bill.
- [ ] AC10. Giả lập MST `0000000001` (Lỗi chắc chắn từ Issue): không thử lại; Cần xuất tay với lỗi của nhà cung cấp.
- [ ] AC11. Giả lập MST `0000000004` (Đã tạo): tự gọi Gửi tiếp.
- [ ] AC12. Lịch thử lại đúng 2/5/15/30/60 phút, tối đa 8 lần rồi Cần xuất tay (kiểm bằng đồng hồ giả trong hàm thuần, không chờ thật).
- [ ] AC13. Thu ngân bấm Xuất tay bill đang Chờ: chỉ một hóa đơn; dòng hàng đợi thành Xong.
- [ ] AC14. Tắt app khi còn dòng Chờ, mở lại: xuất bù; dòng `Đang gửi` sót lại được Kiểm tra lại, không gửi lại.
- [ ] AC15. Danh sách HĐĐT: cột Tự động, lọc Cần xuất tay, nút Thử tự động lại; huy hiệu số trên menu HĐĐT đúng và tự cập nhật.
- [ ] AC16. Nhật ký `HDDT_NHATKY` có dòng "Đổi chế độ" và mọi lần gọi tự động ghi "(tự động)"; không có mật khẩu/token.
- [ ] AC17. Build đạt, không cảnh báo mới; file `.cs` mới ≤ 500 dòng; `tools/check/Test-Rules.ps1` ĐẠT.

## 2. Kế hoạch implement

1. `Kazuko_FnB.Domain`: `EInvoiceIssueMode` (Manual/Auto), `EInvoiceAutoItem` (dòng hàng đợi), thêm `Mode`, `AutoSince` vào `EInvoiceConnection`.
2. `Kazuko_FnB.Data`: nâng schema file HĐĐT (cột mới + `HDDT_TUDONG`); repository hàng đợi: dò bill đủ điều kiện theo `GIOTHANHTOAN` (đọc `DATA.FDB`), thêm/đọc/cập nhật dòng.
3. `Kazuko_FnB.Services/EInvoice`: `EInvoiceAutoRules` (hàm thuần: bảng §6, lịch thử lại, nhận đồng hồ làm tham số); `EInvoiceAutoQueue` (luồng nền, `Wake()`, sự kiện kết quả) gọi `Issue`/`SendPending`/`CheckAgain` sẵn có.
4. `Kazuko_FnB.UI`: nhóm Chế độ phát hành trong `EInvoiceConfigView`; cột/lọc/nút trong `EInvoiceListView`; huy hiệu ở `ExtraMenu` và thẻ Truy cập nhanh; khởi động/dừng hàng đợi theo đăng nhập; gọi `Wake()` sau `ExecutePayment` thành công (máy quầy và Order từ xa).
5. Brief `docs/briefs/hddt-tu-dong.md`.

Giao `agy`: `-Spec docs/specs/hddt-tu-dong/index.md`; dặn: không viết đường gửi mới, chỉ gọi hàm của `EInvoiceService`; tên cột Firebird đúng spec; không `@param` trong `COALESCE`/`CASE`.

## 3. Rủi ro

- **Phát hành thật hàng loạt:** lỗi trong điều kiện §2 có thể xuất hóa đơn cho bill không nên xuất. Giảm rủi ro: mặc định Thủ công, mốc `MOCTUDONG`, kiểm kỹ với Giả lập trước; bật thật ở một cửa hàng trước.
- Chưa có tài khoản thử của nhà cung cấp nào: hành vi thật (thời gian ký, mã lỗi) chưa kiểm được.
- Nhà cung cấp chưa có khóa chống trùng (MobiFone, [`../hoa-don-dien-tu/nha-cung-cap.md`](../hoa-don-dien-tu/nha-cung-cap.md) §3): tự động dễ trùng hơn tay. Đề xuất: chặn chế độ Tự động với MobiFone tới khi chốt cách tra (Q2).
- Bill sửa sau khi tự xuất vẫn cần thu ngân lập thay thế tay; quán bật Tự động dễ quên hơn.

## 4. Câu hỏi mở

- **Q1.** Khách lẻ có muốn hỏi nhanh MST lúc thanh toán (nút "Lấy hóa đơn công ty") không? Đề xuất: không ở đợt này; khách cần hóa đơn công ty thì gắn khách vào bill trước khi thanh toán.
- **Q2.** Chặn Tự động với nhà cung cấp chưa có khóa chống trùng (MobiFone)? Đề xuất: chặn.
- **Q3.** Lịch thử lại và số lần tối đa (2/5/15/30/60 phút, 8 lần) có cần cho chỉnh trong cấu hình? Đề xuất: không, cố định.
