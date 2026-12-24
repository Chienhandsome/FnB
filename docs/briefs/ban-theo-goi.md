# Brief: Bán theo gói và soát nghiệp vụ ngành

Spec [ban-theo-goi](../specs/ban-theo-goi/index.md), **Chiến duyệt 24/12/2026 theo đề xuất**. Kế hoạch đợt 1: [dot-1](../specs/ban-theo-goi/dot-1.md). Chưa sửa mã, chưa commit.

## Đã làm
- Bước 1 của `PROMPT_GOI.txt`: xếp phần cho menu, báo cáo, việc nền, công tắc, lệnh điện thoại; rà B1–B4; so với KV mới.
- Truy vấn trên bản chép `DATA.fdb` và `TEMPLATE.FDB`; tệp nguồn không đổi.

## Cần nhớ
- `KivaroKey.cs`: chỉ thêm `Features` và `Allows`, không chép đè bản của Khôi.
- Hủy hóa đơn sau khi đổi gói đúng sẵn; **sửa** hóa đơn mới sai. Sáu chỗ T1–T6 ở `phan-a-cach-lam.md` §4.
- Đợt 3 (tiền, kho, nợ) chờ đợt 1 của phiên máy chủ và máy con lên main. Chưa bán gói thấp trước khi xong đợt 3.
- Còn phải gửi Khôi: mã `TICHDIEM`, `APPFOOD`, `clients=N`. Bảng báo giá chưa khớp (xem index, Việc ngoài phần mềm).

## Chưa kiểm
- Chưa build, chưa mở app, chưa có ảnh màn. Mọi mục nghiệm thu G1–G17, N1–N7 chưa chạy.
- Cột giá vốn, nợ, điểm trong từng mẫu báo cáo và mẫu in.
- Trả món đã gửi bếp rồi thanh toán ngay: đọc mã thấy bếp có thể không được báo, chưa dựng lại.

## Đợt 1 (24/12/2026): mã đã viết, CHƯA thử
- Base `b5de078`, nhánh `claude/beautiful-joliot-3601bb`, chưa push. Claude tự viết.
- Lõi: `FeatureGate.cs`, `FeatureMap.cs`; `MainForm.Features.cs` nhận gói mới khi app đang mở (đồng hồ 1 giây, đợi đóng hộp thoại).
- Build Debug 0 lỗi; Test-Rules đạt. Chưa build Release, chưa mở app, chưa chạy G1-G17, chưa selftest.
- Thử tiếp: key ký bằng cặp khóa tự tạo, nạp qua `LicenseGate.Configure`. Không ghi key thử vào ProgramData, tránh đè key thật của máy.
- Để đợt 3: phần con trong màn Cơ bản (tab Định lượng, nợ/thẻ/điểm ở Khách hàng, kiểu trạm "Màn hình"), ép tắt công tắc, tiền, kho, nợ.
- Chưa bán gói thấp trước khi xong đợt 3.
