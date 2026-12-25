# Brief: Bán theo gói và soát nghiệp vụ ngành

Spec [ban-theo-goi](../specs/ban-theo-goi/index.md), **Chiến duyệt 24/12/2026 theo đề xuất**. Kế hoạch đợt 1: [dot-1](../specs/ban-theo-goi/dot-1.md).

## Đã làm
- Bước 1 của `PROMPT_GOI.txt`: xếp phần cho menu, báo cáo, việc nền, công tắc, lệnh điện thoại; rà B1–B4; so với KV mới.
- Truy vấn trên bản chép `DATA.fdb` và `TEMPLATE.FDB`; tệp nguồn không đổi.

## Cần nhớ
- `KivaroKey.cs`: chỉ thêm `Features` và `Allows`, không chép đè bản của Khôi.
- Hủy hóa đơn sau khi đổi gói đúng sẵn; **sửa** hóa đơn mới sai. Sáu chỗ T1–T6 ở `phan-a-cach-lam.md` §4.
- Chưa bán gói thấp trước khi đợt 3 lên main.
- Yêu cầu gửi Khôi (`TICHDIEM`, `APPFOOD`, `clients=N`) nằm ở `docs/yeu-cau-trang-cap-key.md`. Bảng báo giá chưa khớp (xem index, Việc ngoài phần mềm).

## Chưa kiểm
- N1–N7 (phần B) và G16 chưa chạy.
- Cột giá vốn, nợ, điểm trong từng mẫu báo cáo và mẫu in.
- Trả món đã gửi bếp rồi thanh toán ngay: đọc mã thấy bếp có thể không được báo, chưa dựng lại.

## Đợt 1 (24–25/12/2026): xong phần giao diện, lên main 25/12 (`aec8c2e`)
- Nhánh `claude/beautiful-joliot-3601bb`, đã gộp main `2ea48a6`. Claude tự viết. Lõi: `FeatureGate.cs`, `FeatureMap.cs`, `MainForm.Features.cs`.
- Thử bằng chương trình nạp key tự ký, trên bản chép `TEMPLATE.FDB`: Cơ bản, Cơ bản + kho, Chuyên nghiệp, Cao cấp; đổi gói khi app đang mở, khi có hộp thoại, 6 lần liên tục; key bị khóa; web bếp, màn phụ, TV. Đạt hết. Bản Release không nhận khóa thử.
- Sửa khi thử: máy con không nhận gói mới nếu key chỉ đổi dòng `features` (`SharedLicence.SameAs`); nút "Xuất HĐĐT" ở Quản lý bán hàng còn hiện.
- Chưa kiểm: người bấm tay, máy con thật, màn phụ và TV thật, dữ liệu quán thật, selftest.

## Đợt 3 (25/12/2026): xong ở nhánh `claude/beautiful-joliot-3601bb`, CHƯA lên main
- Kế hoạch và chỗ làm khác: [dot-3](../specs/ban-theo-goi/dot-3.md). Lõi: `FeatureRules.cs`, `FeatureSet.cs`, `TableService.Features.cs`.
- Thử trên bản chép `TEMPLATE.FDB`: 77 ý luật (G4, G7–G12, G14, G18–G22), G13 tới bước ghi đã in, lưu Mặt hàng/Khách hàng khi ẩn ô, tạm tính Cơ bản không in nợ cũ: đạt. G23, G24: key đủ, dữ liệu ghi ra giống hệt bản `ac4ee8a` ở cả FnB và Trà Sữa.
- Chưa kiểm: người bấm tay, in giấy thật, điện thoại thật, máy con, dữ liệu quán thật, nhắc kiểm kê khi nâng gói. Selftest (Chiến cho chạy 25/12, bản FnB): 2594 đạt, 41 lỗi; 41 ca đó trùng cả tên lẫn chi tiết với mốc 24/12, không lỗi mới. Bản Trà Sữa chưa chạy selftest.
