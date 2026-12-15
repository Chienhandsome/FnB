# hddt-kzpos-d — AppFood: combo, nhắc lại đơn Mới, lọc nhanh + Báo cáo, thẻ nền tảng (phiếu d)

Spec: `docs/specs/hddt-appfood-kzpos/index.md` §3.2–3.5, AC7–AC10. Issue #133 (đã đóng).

## Đã làm (commit b861485, agy gemini-4-neon-high, 2 vòng)
- §3.2 Ánh xạ món: cột Loại (Món/Combo, suy từ DLOAIMATHANGID 4/5 của mặt hàng POS); Thêm tay tách Mã món hãng + Tên món hãng. In chế biến đơn có combo: bỏ dòng combo cha, in món con theo DDINHLUONG × số lượng (giống bán tại quầy, ServicePrintRepository lọc loại 4/5/7). Không làm ánh xạ NVL (Q3).
- §3.3 "Nhắc lại đơn Mới sau (giây)" ở chân trái tab Cấu hình, lưu theo máy (appfood-remind-seconds.txt cạnh cấu hình). 0 = như cũ. Âm báo poller khi không xem tab giữ như cũ; nhắc lại chỉ thêm lần lặp.
- §3.4 Đơn hàng: 4 nút lọc nhanh (nút đang chọn màu cam, còn lại trung tính); lọc chi tiết loại trừ hết thì tự về Tất cả. Tab Báo cáo: kỳ + cửa hàng, 4 ô, bảng theo nền tảng, Xuất Excel; chỉ đọc _APPFOOD.FDB.
- §3.5 Tab Cấu hình: 4 thẻ nền tảng (chấm màu, "Đã bật · <tài khoản>"/"Chưa bật", ON/OFF). Ô chọn Cửa hàng đầu tab giữ như P2; ô Cửa hàng nhận đơn chỉ hiện khi chia cửa hàng và đang sửa kết nối dùng chung. Schema _APPFOOD 2→3 (AF_KETNOI.CUAHANGNHANDONID).
- Vòng 2 do Claude bắt khi đọc diff: agy bỏ ô chọn Cửa hàng; Đã hủy luôn rỗng; bỏ âm báo poller; cột món chưa định dạng.

## Định nghĩa Báo cáo (Chiến chốt 15/12, ghi ở spec §3.4)
- Tiền hãng thu = tổng TONGTHU của đơn không hủy; Món hủy = số món của đơn Từ chối/Hủy (AF_DONCHITIET không có cột hủy từng món).

## Chưa kiểm
- Selftest chưa chạy (15 ca trong SelfTest.HddtKzposD/D2/D3.cs).
- Ảnh dựng 4 tab với DB dev (không có đơn); chưa xem số liệu thật, chưa in thử phiếu bếp combo.
