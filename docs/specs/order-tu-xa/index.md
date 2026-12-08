# Spec: Order từ xa qua điện thoại / iPad (nội mạng, quét QR)

- Trạng thái: **ĐÃ DUYỆT 08/12/2026** (Chiến: "Duyệt theo đề xuất", Q1–Q6 lấy đề xuất, xem [nghiem-thu.md](nghiem-thu.md)). Chưa có code.
- Base: `origin/main` @ `0643683`
- Loại: **nặng** (đụng tiền: thanh toán tiền mặt và chuyển khoản trên điện thoại). Không đổi cấu trúc `DATA.FDB`.
- Nguồn: yêu cầu của Chiến 08/12/2026; app gốc [`pos-tap-nghiep-vu-may-tinh-bang.md`](../../pos-tap-nghiep-vu-may-tinh-bang.md)
  (server "Dịch vụ máy tính bảng", cổng 6868, app Android); luật bán hàng desktop [`su-dung-dich-vu.md`](../su-dung-dich-vu.md);
  quỹ [`quy-tien.md`](../quy-tien.md); trạm chế biến [`tram-che-bien/`](../tram-che-bien/index.md).

## Bối cảnh

Nhân viên chạy bàn cần gọi món ngay tại bàn bằng điện thoại hoặc iPad, không phải chạy về quầy. App gốc làm việc này
bằng một server HTTP nhúng trên máy quầy và app Android cài riêng; server đó có nhiều lỗ hổng (đăng nhập chỉ bằng mã,
SQL ghép chuỗi, 28/38 lệnh không kiểm quyền) và tính bill theo logic riêng, lệch desktop ở vài chỗ.

Menu "Từ xa" đã có trên thanh menu (spec [`appfood-hddt-tu-xa.md`](../appfood-hddt-tu-xa.md)), hiện mở tab "sẽ được bổ sung".

## Quyết định của Chiến (08/12/2026)

| # | Quyết định |
|---|---|
| C1 | Client là **trang web** mở bằng trình duyệt sau khi quét QR, không cài app. Thiết bị chủ yếu: điện thoại, iPad. |
| C2 | Phạm vi trên điện thoại: **order món; chuyển bàn, gộp bàn, chuyển món; thanh toán tiền mặt và chuyển khoản**. |
| C3 | Quét QR để kết nối, sau đó **mỗi nhân viên đăng nhập tài khoản riêng**, quyền như trên desktop. |
| C4 | Món chọn xong nằm chờ; nhân viên bấm **"Gửi bếp"** mới in/chuyển xuống trạm chế biến. |
| C5 | Hai nơi cùng sửa một bàn: **khóa bàn 120 giây như gốc**; máy quầy tự cập nhật sơ đồ bàn khi điện thoại sửa. |
| C6 | Server **chạy trong app desktop** của máy quầy (Firebird Embedded chỉ cho một tiến trình mở dữ liệu). |
| C7 | Web app từ xa **không cần đăng ký bản quyền thiết bị** (bỏ dùng thử 20 ngày của gốc). |
| C8 | Mạng ở quán chưa biết: spec xử lý đủ các kiểu (một lớp mạng, router nối tầng, Wi-Fi khách) và có hướng dẫn cài đặt. |

## Mục tiêu

1. Nhân viên quét QR, đăng nhập, gọi món tại bàn trong vài thao tác chạm; món ra đúng trạm chế biến khi bấm Gửi bếp.
2. Tiền, giá, kho, khóa bàn **tính y như desktop** vì dùng chung một lớp nghiệp vụ (`TableService`), không viết lại công thức.
3. Chạy được khi điện thoại và máy quầy nằm sau nhiều router, miễn là điện thoại tới được IP máy quầy.
4. Không mang theo lỗ hổng bảo mật của server gốc.

## Phạm vi

**Làm:** server web nhúng trong app desktop; tab **"Từ xa"** để bật/tắt, xem QR, xem thiết bị đang kết nối; web app gồm
đăng nhập, sơ đồ bàn, gọi món (nhóm, tìm, ảnh, số lượng, ghi chú, ghi chú nhanh), sửa/xóa dòng, Gửi bếp, chuyển bàn,
gộp bàn, chuyển món, thanh toán tiền mặt / chuyển khoản; hướng dẫn cài mạng.

**KHÔNG làm (v1):** giảm giá dòng/bill, phí dịch vụ, thuế sửa tay, in tạm tính, in lại bill, hủy bill, thanh toán chung
nhiều bàn, quẹt thẻ, voucher, thẻ trả trước, điểm tích lũy, ghi nợ, chọn khách hàng, combo mở, tiền giờ / karaoke,
màn hình bếp trên điện thoại, truy cập từ ngoài internet, bản quyền thiết bị, app cài đặt (APK/iOS).
Bill cần các việc trên thì làm tại máy quầy; điện thoại báo rõ (xem [nghiep-vu.md](nghiep-vu.md) §6).

## Các file

| File | Nội dung |
|---|---|
| [nghiep-vu.md](nghiep-vu.md) | Kết nối, đăng nhập, quyền, gọi món, Gửi bếp, chuyển/gộp, thanh toán, khóa bàn, đồng bộ máy quầy |
| [ky-thuat-va-mang.md](ky-thuat-va-mang.md) | Server nhúng, API, bảo mật, QR, cấu hình, các kiểu mạng, hướng dẫn cài đặt |
| [giao-dien.md](giao-dien.md) | Tab "Từ xa" trên desktop, các màn của web app trên điện thoại / iPad |
| [nghiem-thu.md](nghiem-thu.md) | Acceptance criteria, kế hoạch implement, rủi ro, câu hỏi mở |
