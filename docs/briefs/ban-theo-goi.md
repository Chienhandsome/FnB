# Brief: Bán theo gói và soát nghiệp vụ ngành

Spec [ban-theo-goi](../specs/ban-theo-goi/index.md), **Chiến duyệt 24/12/2026 theo đề xuất**. Kế hoạch đợt 1: [dot-1](../specs/ban-theo-goi/dot-1.md).

## Đã làm
- Bước 1 của `PROMPT_GOI.txt`: xếp phần cho menu, báo cáo, việc nền, công tắc, lệnh điện thoại; rà B1–B4; so với KV mới.
- Truy vấn trên bản chép `DATA.fdb` và `TEMPLATE.FDB`; tệp nguồn không đổi.

## Cần nhớ
- `KivaroKey.cs`: chỉ thêm `Features` và `Allows`, không chép đè bản của Khôi.
- Hủy hóa đơn sau khi đổi gói đúng sẵn; **sửa** hóa đơn mới sai. Sáu chỗ T1–T6 ở `phan-a-cach-lam.md` §4.
- Đợt 3 (tiền, kho, nợ) làm được rồi: máy chủ, máy con đã lên main. Chưa bán gói thấp trước khi xong đợt 3.
- Yêu cầu gửi Khôi (`TICHDIEM`, `APPFOOD`, `clients=N`) nằm ở `docs/yeu-cau-trang-cap-key.md`. Bảng báo giá chưa khớp (xem index, Việc ngoài phần mềm).

## Chưa kiểm
- N1–N7 và phần tiền, kho, nợ của G1–G17 chưa chạy (thuộc đợt 3 và phần B).
- Cột giá vốn, nợ, điểm trong từng mẫu báo cáo và mẫu in.
- Trả món đã gửi bếp rồi thanh toán ngay: đọc mã thấy bếp có thể không được báo, chưa dựng lại.

## Đợt 1 (24–25/12/2026): xong phần giao diện, lên main 25/12 (`aec8c2e`)
- Nhánh `claude/beautiful-joliot-3601bb`, đã gộp main `2ea48a6`. Claude tự viết. Lõi: `FeatureGate.cs`, `FeatureMap.cs`, `MainForm.Features.cs`.
- Thử bằng chương trình nạp key tự ký, trên bản chép `TEMPLATE.FDB`: Cơ bản, Cơ bản + kho, Chuyên nghiệp, Cao cấp; đổi gói khi app đang mở, khi có hộp thoại, 6 lần liên tục; key bị khóa; web bếp, màn phụ, TV. Đạt hết. Bản Release không nhận khóa thử.
- Sửa khi thử: máy con không nhận gói mới nếu key chỉ đổi dòng `features` (`SharedLicence.SameAs`); nút "Xuất HĐĐT" ở Quản lý bán hàng còn hiện.
- Chưa kiểm: người bấm tay, máy con thật, màn phụ và TV thật, dữ liệu quán thật, selftest.
- Để đợt 3: phần con trong màn Cơ bản (tab Định lượng, nợ/thẻ/điểm ở Khách hàng, ô thanh toán, trạm bếp kiểu "Màn hình"), ép tắt công tắc, tiền, kho, nợ.
