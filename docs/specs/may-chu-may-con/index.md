# Spec: Máy chủ và máy con

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 24/12/2026: "Duyệt theo đề xuất, bắt đầu làm đợt 0"; còn câu hỏi 1 về key chờ trả lời trước đợt 5). Loại **nặng** (tiền, kho, khóa bàn).
- Base: `origin/main` @ `c1a1408`. Thay [`ket-noi-may-chu-firebird.md`](../ket-noi-may-chu-firebird.md).
- Cách nói: **máy chủ** là PC giữ dữ liệu, vẫn bán hàng bình thường. **Máy con** là PC khác dùng chung dữ liệu đó.

## Bối cảnh
App chỉ mở được tệp dữ liệu nằm trên chính máy đó, nên cài 10 PC sẽ thành 10 bộ dữ liệu riêng. Công ty muốn bán gói 1 máy chủ + nhiều máy con. Chưa bán máy con trước khi spec này làm và thử xong.

## Mục tiêu
1. Máy chủ và tối đa 10 máy con cùng bán trên một dữ liệu trong mạng nội bộ, số liệu đúng.
2. Cài máy con không cần người biết Firebird: nhập địa chỉ và mã ghép là xong.
3. Đứt mạng thì báo rõ, không sai tiền, không sai kho.
4. Quán 1 máy dùng y như cũ, không cài thêm gì.

## Phạm vi
Làm: bật máy chủ, ghép máy con, khóa khi nhiều máy cùng ghi, xử lý đứt mạng, chặn việc chỉ máy chủ được làm, khớp phiên bản, đếm máy con theo key. Cả bản desktop và bản cảm ứng.

KHÔNG làm:
- Bán khi đứt mạng rồi đồng bộ sau. Nối qua internet hoặc nhiều chi nhánh.
- Đổi cấu trúc `DATA.FDB`. Đổi máy chủ cấp key. Tự cập nhật máy con từ máy chủ.
- Giá bán gói máy con (phiên báo giá lo).

## Hiện trạng
Đo 24/12 trên bản chép `DATA.fdb`, hai kết nối nhúng trong một tiến trình, dùng đúng thư viện của app:

| Việc | Kết quả |
|---|---|
| Hai kết nối cùng sửa một bàn | Kết nối sau **chờ vô hạn** (dừng thử sau 25 giây), app sẽ đứng màn hình |
| Một kết nối chỉ **đọc** dòng đang được sửa | Cũng chờ vô hạn. Đổi kiểu đọc thì xong trong 3 ms |
| Hai kết nối cùng tạo bộ đếm số hóa đơn của ngày mới | Cả hai cùng tạo được: **có thể trùng số** |
| Khóa một dòng, hạn chờ 2 giây | Máy sau báo lỗi sau 2,0 giây; máy trước ghi xong thì máy sau thấy số mới |

Đọc mã, chưa dựng lại bằng máy thật:
- Khóa bàn so theo **tài khoản**: hai PC cùng đăng nhập `thungan` thì không chặn nhau. App gốc chặn cả trường hợp này.
- Hai máy cùng thanh toán có thể cùng thấy "còn 1" rồi cùng bán, làm âm kho. Voucher, thẻ trả trước, điểm cũng vậy.
- Mỗi máy tự đọc cấu hình một lần, không biết máy khác vừa đổi.
- Màn đăng nhập đã có lựa chọn "Máy chủ Firebird" nhưng báo chưa hỗ trợ.
- Mã nguồn app gốc không cho thấy cách nối máy chủ (nằm trong `No1Lib`), nên phần kết nối là thiết kế mới. Phần khóa bàn 120 giây lấy theo app gốc.

## Các phần
- [ket-noi.md](ket-noi.md): cách kết nối, bật máy chủ, ghép máy, đứt mạng, phiên bản, key.
- [nghiep-vu.md](nghiep-vu.md): nhiều máy cùng ghi, việc chỉ máy chủ được làm.
- [nghiem-thu.md](nghiem-thu.md): tiêu chí, ca thử, các đợt, rủi ro, **câu hỏi cho Chiến**.

## Thay quyết định cũ
| Cũ | Nay |
|---|---|
| Chiến gác chế độ máy chủ (10/12) | Làm theo spec này |
| `kich-hoat-ban-quyen`: mỗi máy trạm cần một mã | Máy con dùng key của máy chủ, không cần key riêng |
| `HeThongChayNhieuMayTram` do người dùng bật | Có máy con thì luôn coi là bật |
| Khóa bàn so theo tài khoản | So theo tài khoản **và** máy |
