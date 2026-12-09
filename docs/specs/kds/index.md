# Spec: Màn hình bếp (KDS) theo trạm chế biến

- Trạng thái: **ĐÃ DUYỆT 09/12/2026** (Chiến: "Duyệt cả 3"; các mục [mặc định Claude] và Q1–Q4 theo đề xuất: trang web trong LAN, chỉ hiển thị không ghi vào bill, giữ 4 bước + Xong ngay, ngưỡng màu cố định)
- Base: `origin/main` @ `ce76652`
- Loại: **nặng** (luồng mới, có máy chủ LAN; không đụng tiền/kho/công nợ, không đổi `DATA.FDB`).
- Nguồn: đối chiếu KZPOS 09/12/2026 (`D:\DownLoad\doi-chieu-kzpos-flow-09-12.md` §3). Chiến chốt 09/12: làm **KDS trước** màn hình phụ cho khách.
- Dựa trên: [`../tram-che-bien/index.md`](../tram-che-bien/index.md) (trạm, nhóm → trạm, F10 theo trạm), [`../cau-hinh-may-in.md`](../cau-hinh-may-in.md) (trạm cấu hình ở Quản trị ▸ Cấu hình máy in), [`../order-tu-xa/`](../order-tu-xa/) (máy chủ HTTP trong LAN), [`../appfood/index.md`](../appfood/index.md).

## Bối cảnh

Hiện mỗi trạm chế biến chỉ nhận **phiếu giấy** khi bấm F10. Bếp không biết món nào đã làm, món nào bị hủy sau khi in, đơn AppFood chen vào lúc nào. KZPOS có màn hình bếp theo trạm: món hiện thành thẻ, bếp chạm để chuyển Tiếp nhận → Chuẩn bị → Đang chế biến → xong thì ẩn; món bị hủy đỏ nhấp nháy, chuông/giọng đọc báo.

FnB chưa có dữ liệu trạng thái món: `KitchenStationService` chỉ quản lý trạm và gán nhóm; `TINCHEBIEN` chỉ ghi số đã in và bị xóa khi thanh toán. KDS là phần mới hoàn toàn.

CSDL chạy Firebird **embedded** trong app quầy, máy khác không mở trực tiếp được. FnB đã có máy chủ HTTP trong LAN cho Order từ xa (`RemoteOrderServer`): KDS dùng lại máy chủ này, bếp mở **trang web** trên TV/máy tính bảng/máy tính bất kỳ trong mạng quán.

## Mục tiêu

1. Mỗi trạm chọn nhận món bằng **in giấy**, **màn hình** hoặc **cả hai**.
2. Món gửi bếp (F10 ở quầy, Gửi bếp từ điện thoại, đơn AppFood được nhận) hiện ngay trên màn của đúng trạm.
3. Bếp chạm để đổi trạng thái món; món xong tự ẩn; món hủy báo nổi bật tới khi bếp xác nhận.
4. Báo âm thanh theo sự kiện, chỉnh được trên từng màn.
5. Quán không bật màn hình thì mọi thứ y như hiện nay.

## Phạm vi

- **Làm:** cột chế độ hiển thị của trạm; bảng món KDS trong file `DATA_TRAM.FDB`; ghi món vào KDS ở 3 nguồn; trang web KDS (chọn trạm, lưới thẻ, bộ đếm, chạm đổi trạng thái, xem lại món xong, cảnh báo); bật/tắt KDS và ghép thiết bị ở máy quầy; dọn món cũ.
- **Không làm:**
  - Ghi trạng thái món vào bill / `DATA.FDB`, hiện "đã xong" ở màn Sử dụng dịch vụ (Q2).
  - Màn hình phụ cho khách, TV quảng cáo (việc sau, dùng lại máy chủ LAN này).
  - Gom món giống nhau giữa các bàn, ước lượng thời gian làm, báo cáo năng suất bếp.
  - In tem món; đổi mẫu phiếu chế biến; đổi cách tính phần cần in của F10.
  - Truy cập từ internet (chỉ LAN, như Order từ xa).

## Các file phần

| File | Nội dung |
|---|---|
| [`nghiep-vu.md`](nghiep-vu.md) | Chế độ trạm, dữ liệu món KDS, 3 nguồn ghi món, trạng thái, hủy món, dọn dẹp, máy chủ và ghép thiết bị |
| [`giao-dien.md`](giao-dien.md) | Trang web KDS (thẻ món, bộ đếm, cảnh báo, cài đặt màn), chỗ bật ở máy quầy |
| [`nghiem-thu.md`](nghiem-thu.md) | Acceptance criteria, kế hoạch implement, rủi ro, câu hỏi mở |
