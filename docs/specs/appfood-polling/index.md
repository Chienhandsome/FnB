# Spec: AppFood P2 — nhận đơn từ hãng bằng hỏi định kỳ (polling)

- Trạng thái: **ĐÃ DUYỆT 09/12/2026** (Chiến: "Duyệt cả 3"; các mục [mặc định Claude] và Q1–Q2 theo đề xuất: tự nhận đơn mặc định tắt, hãng hủy đơn đã nhận thì in phiếu hủy; Q3 hãng đầu tiên vẫn mở)
- Base: `origin/main` @ `ce76652`
- Loại: **nặng** (gọi API đối tác thật, đổi trạng thái đơn phía hãng). Không đụng tiền/kho/công nợ.
- Nguồn: đối chiếu KZPOS 09/12/2026 (`D:\DownLoad\doi-chieu-kzpos-flow-09-12.md` §2). Chiến chốt 09/12: nhận đơn bằng **cách (a) polling API hãng**.
- Nối tiếp [`../appfood/index.md`](../appfood/index.md) (P1 đã code). Giữ nguyên file dữ liệu, trạng thái đơn, ánh xạ món, in chế biến của P1; file này chỉ thêm đường nhận đơn tự động và đẩy trạng thái lên hãng.

## Bối cảnh

P1 chỉ có đơn nhập tay và đơn giả lập. KZPOS nhận đơn bằng webhook trên máy chủ đám mây của họ; FnB là app desktop một quán, không có địa chỉ công khai nên không nhận webhook trực tiếp. Chiến chọn: app **tự hỏi API hãng theo chu kỳ** để lấy đơn mới và cập nhật đơn đã có.

Chưa có khóa đối tác và tài liệu API của hãng nào ([`../appfood/nghiem-thu.md`](../appfood/nghiem-thu.md) §4 Q1, Q2). Vì vậy spec này làm **khung polling dùng chung + bộ giả lập polling**; lớp nối thật của từng hãng là spec riêng khi có tài liệu (như HĐĐT sửa đổi 3).

## Mục tiêu

1. Một luồng nền hỏi đơn của mọi nền tảng đang bật ở chế độ Tự động, theo chu kỳ cấu hình được.
2. Đơn mới tự vào màn AppFood như đơn nhập tay (trạng thái Mới, báo đơn mới, cảnh báo quá hạn của P1).
3. Thao tác của quán (Xác nhận, Từ chối, Sẵn sàng, Hoàn tất, Hủy) được đẩy lên hãng; hãng hủy/đổi trạng thái thì app cập nhật theo.
4. **Tự nhận đơn** như KZPOS: đơn Mới quá thời gian chờ thì tự Xác nhận và in chế biến (tùy chọn, mặc định tắt).
5. Mất mạng, hãng lỗi, app tắt: không mất đơn khi có lại, không nhân đôi đơn.

## Phạm vi

- **Làm:** cấu hình tài khoản hãng (P1 đang để mờ), chế độ Tự động; `IAppFoodProvider` mở rộng cho polling; luồng nền; chống trùng; đồng bộ trạng thái hai chiều; tự nhận đơn; trạng thái kết nối trên màn; `SimulatedProvider` chạy theo polling; nhật ký.
- **Không làm:**
  - Lớp nối thật GrabFood/ShopeeFood/beFood/Xanh SM Ngon (spec riêng từng hãng khi có tài liệu + khóa).
  - Webhook, relay đám mây (cách b); nhúng trang ShopeeFood (P2a, spec riêng đã duyệt).
  - Tạo bill `TDONHANG`, trừ kho, doanh thu/hoa hồng (vẫn chờ Chiến chốt Q3 của P1).
  - Ánh xạ combo và nguyên vật liệu, đẩy thực đơn/hết món, báo cáo AppFood (việc riêng).
  - Đẩy đơn lên màn hình bếp KDS: làm trong spec [`../kds/index.md`](../kds/index.md).

## Các file phần

| File | Nội dung |
|---|---|
| [`nghiep-vu.md`](nghiep-vu.md) | Cấu hình, lớp giao tiếp, chu kỳ hỏi, chống trùng, đồng bộ trạng thái, tự nhận đơn, lỗi và mất mạng |
| [`giao-dien.md`](giao-dien.md) | Tab Cấu hình (tài khoản hãng), trạng thái kết nối, đơn từ hãng ở tab Đơn hàng |
| [`nghiem-thu.md`](nghiem-thu.md) | Acceptance criteria, kế hoạch implement, rủi ro, câu hỏi mở |
