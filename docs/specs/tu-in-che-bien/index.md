# Tự in chế biến (desktop và cảm ứng)

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 11/12/2026)
- Nguồn: `SFORM/Hóa đơn nhà hàng` (`code.cs`, `ts_code.cs`), `SFORM/Sử dụng dịch vụ`, `SFORM/In chế biến`.

## Bối cảnh
App gốc tự gửi món xuống bếp khi bật `TuDongInPhaCheSauKhiGoiMon`. Bản mới có đọc thiết lập này nhưng chưa dùng, nên
chỉ in khi bấm "Chế biến". Quán đang bật mà chuyển sang bản mới sẽ sót món.

## Mục tiêu
Làm đúng các thời điểm tự in của app gốc. Cách tính món chưa in, trạm, mẫu phiếu giữ nguyên.

## Khi nào có tác dụng
Cả hai thiết lập `SuDungChucNangInXuongBep = 30` và `TuDongInPhaCheSauKhiGoiMon = 30`. Thiếu một trong hai: không có
gì thay đổi so với hiện nay (mặc định tự in đang tắt).

## Desktop (màn Sử dụng dịch vụ): đếm ngược
- Sau khi thêm món, tăng, giảm, đặt số lượng, xóa món: bắt đầu đếm `ThoiGianTuDongIn` giây (mặc định 10). Mỗi thay
  đổi mới đếm lại từ đầu. Có thanh tiến trình dưới phần tổng tiền, chạy từ đầy về rỗng.
- Hết giờ: in phần chưa in của hóa đơn đang đếm.
- Đang đếm mà gặp một trong các việc sau thì **in ngay, trước khi làm việc đó**: chọn bàn/hóa đơn khác, tải lại hóa
  đơn, thanh toán, chuyển bàn, gộp bàn, rời màn Sử dụng dịch vụ (kể cả đăng xuất, đóng app).
- Không đang đếm thì các việc trên không in (như gốc).
- `ThoiGianTuDongIn = 0`: in ngay sau mỗi thay đổi (xem câu hỏi 1).

## Cảm ứng (màn gọi món): không đếm ngược
In phần chưa in tại hai lúc, đúng như bản cảm ứng gốc:
- bấm "Đóng cửa sổ" (hoặc Esc) để rời màn gọi món;
- bấm "Thanh toán", sau cảnh báo hóa đơn ngày cũ và trước hộp xác nhận. Hủy ở hộp xác nhận thì phiếu đã in vẫn giữ.

Chuyển bàn, gộp bàn trên cảm ứng không tự in (như gốc); món chưa in đi theo hóa đơn.

## Khi tự in
- Dùng đúng đường in hiện có (`KitchenPrintCoordinator`, tham số tự in): ghi `TINCHEBIEN` sau khi in được, lưu vết
  "In pha chế tự động". Không hỏi, không báo khi không có món chưa in.
- Hóa đơn đã thanh toán: không in.
- Trạm thiếu máy in hoặc in lỗi: món đó **không** đánh dấu đã in. Cảm ứng: mở hộp "In chế biến" để người dùng thấy
  (như gốc). Desktop: hiện cảnh báo nêu trạm lỗi. Sau đó việc đang làm (thanh toán, rời màn) vẫn tiếp tục.

## KHÔNG làm
- Không sửa hộp Cấu hình: ba ô (in xuống bếp, tự in sau khi gọi món, số giây chờ) đã có sẵn ở nhóm "In HĐ và in chế biến" (đính chính 11/12).
- Không đổi đơn từ điện thoại (vẫn chỉ gửi khi bấm, chốt 08/12) và đơn ShopeeFood.
- Không đổi cách tính món chưa in, quyền giảm món sau khi in, cấu trúc CSDL.

## Nghiệm thu
- [ ] Một trong hai thiết lập tắt: không có phiếu nào tự in, không có thanh tiến trình.
- [ ] Desktop: thêm món, chờ đủ giây thì in đúng phần chưa in; thêm tiếp trong lúc đếm thì đếm lại, in một lần.
- [ ] Desktop: đang đếm mà đổi bàn, thanh toán, chuyển/gộp bàn hoặc rời màn thì phiếu của hóa đơn cũ được in trước.
- [ ] Cảm ứng: thêm món rồi Đóng cửa sổ thì in; Thanh toán thì in trước hộp xác nhận; không có món mới thì im lặng.
- [ ] Máy in lỗi: món không bị đánh dấu đã in, có báo, thanh toán vẫn làm được.
- [ ] Không in hai lần cùng một phần (bấm "Chế biến" trong lúc đang đếm thì dừng đếm).
- [ ] Build 0 lỗi, không cảnh báo mới; `Test-Rules` đạt. Selftest mới dùng máy in giả; chỉ chạy khi Chiến đồng ý.

## Kế hoạch
1. Cảm ứng: gọi tự in ở nút đóng và trong `DoPay` (`TouchOrderForm`).
2. Desktop: bộ đếm riêng (file mới), thanh tiến trình, gọi in ở các điểm trên (`ServiceOrderView`, `MainForm`).
3. Đường tự in: trả danh sách lỗi cho người gọi thay vì im lặng.

## Rủi ro / câu hỏi mở
1. **0 giây:** mã desktop gốc có vẻ chỉ in được lần đầu khi đặt 0 giây (chưa chạy thử để xác nhận). Spec theo ý nghĩa
   của thiết lập: in sau mỗi thay đổi.
2. Máy in thật chưa được thử; in đồng bộ nên máy in treo sẽ làm chậm lúc thanh toán.
