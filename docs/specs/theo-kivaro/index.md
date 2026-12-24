# Spec: Chuyển sang Kivaro FnB

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 24/12/2026)
- Base: `origin/main` @ `3cce3bc`
- Nguồn chuẩn: [`DONG_BO_KIVARO/DONG_BO_KIVARO.md`](../../../DONG_BO_KIVARO/DONG_BO_KIVARO.md) (dưới đây gọi là **KV**), `KivaroKey.cs`, `man-khai-bao.png`. Spec này chỉ ghi cách áp vào FnB, không chép lại KV. Hai bên lệch nhau thì theo KV.

## Bối cảnh
App đang tên KAZUKO F&B, key vĩnh viễn cấp offline bằng `kz-license.exe`, dùng thử 30 ngày, hết hạn chỉ chặn tạo mới.

Chiến chốt 24/12/2026:
- Theo Kivaro toàn bộ.
- Chưa có khách nào cài hoặc dùng mã `KZ1`: bỏ hẳn, không chuyển đổi.

## Mục tiêu
Khách khai báo một lần, chủ bấm Kích hoạt trên `admin.kivarosoft.tech`, app tự nhận key và tự mở. Tên, màu, dữ liệu, bộ cài theo khuôn Kivaro.

## Phạm vi
Làm:
- Key online và key dán tay, dùng thử 7 ngày, màn khai báo, màn khóa, xuất dữ liệu.
- Đổ thông tin khai báo vào cấu hình, thương hiệu, bộ cài.
- Áp cho cả bản desktop và bản cảm ứng (`--cam-ung`).

KHÔNG làm:
- Trang quản trị và máy chủ (đã có, ngoài repo này).
- Đổi nghiệp vụ bán hàng, kho, công nợ. Đổi cấu trúc `DATA.FDB`.
- Đổi tên project, namespace, tệp `Kazuko_FnB.exe` (khách không thấy trong màn hình; đổi sẽ đụng làm rối mã và script build).

## Thay quyết định cũ
| Cũ | Nay |
|---|---|
| Toàn bộ [kich-hoat-ban-quyen](../kich-hoat-ban-quyen/index.md) (mã KZ1, vĩnh viễn, 30 ngày, bàn đang mở vẫn thanh toán) | Theo spec này |
| Thư mục `%ProgramData%\KAZUKO FnB` ([thu-muc-data-mac-dinh](../thu-muc-data-mac-dinh/index.md)) | `C:\ProgramData\Kivaro FnB` |
| Nút cam nổi 3D | Nút phẳng, không chuyển sắc |
| Cổng order điện thoại 8686 | 8240–8260 |

## Các phần
- [nghiep-vu.md](nghiep-vu.md): key, dùng thử, trạng thái khóa, đổ cấu hình, xuất dữ liệu.
- [giao-dien.md](giao-dien.md): màn khai báo, màn chờ, màn khóa, thương hiệu.
- [bo-cai.md](bo-cai.md): thư mục, AppId, cài đè, gỡ.
- [nghiem-thu.md](nghiem-thu.md): tiêu chí, kế hoạch, rủi ro, việc cần Chiến.
