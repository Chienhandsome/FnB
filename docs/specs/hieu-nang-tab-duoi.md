# Spec: mở màn danh mục không chậm đi vì tab dưới

- Trạng thái: **ĐÃ IMPLEMENT** (`b656b26`), chờ selftest cuối. Chiến duyệt 03/12/2026.
- Ngày: 2026-12-03. Base: `53d57db`. Loại: nhẹ (chỉ đọc dữ liệu).

## Bối cảnh
- Selftest trên `53d57db`: 1733 đạt, 1 đỏ: "KH §6 (hiệu năng 1.000 khách): mở màn < 1 giây và lọc mượt" (`openMs=1410`, `filterMs=10`). Trước tab dưới ca này đạt.
- `DetailRepository.LoadTabs` chạy ngay khi mở màn. Đo lẻ trên bản copy: `DKHACHHANG` 493 ms lần đầu, 198 ms lần sau; `DBAN` 470 ms; `DNHACUNGCAP` 303 ms. Dùng một kết nối nhưng hỏi CSDL nhiều lượt theo từng bảng, từng cột.

## Mục tiêu
Mở màn có tab dưới nhanh lại, **kết quả tab không đổi**.

## Phạm vi
Làm:
- Giảm số lượt truy vấn trong `DetailRepository.LoadTabs` (đọc siêu dữ liệu theo lô trên cùng kết nối).
- Nếu vẫn chưa đạt: chỉ dựng danh sách tab và tên tab lúc mở màn, cột của một tab dựng khi tab đó được bấm tới.

Không làm:
- Không nhớ đệm qua phiên đăng nhập, qua người dùng hay qua CSDL.
- Không đổi luật tab, dòng, cột, quyền ở [`tab-duoi-cay-trai/nghiep-vu.md`](tab-duoi-cay-trai/nghiep-vu.md).
- Không nới ngưỡng, không sửa ca KH §6. Không đổi cấu trúc CSDL.

## Acceptance criteria
- [ ] Ca KH §6 đạt: mở màn 1.000 khách dưới 1 giây. (chưa chạy)
- [ ] Với `DKHACHHANG`, `DNHACUNGCAP`, `DMATHANG`, `DBAN`, `DVOUCHER`, `DTHETRATRUOC`, `TDATHANG`, màn quản lý `TTHUCHI` và `TDONHANG` (LOAI 1 đến 4): danh sách tab, tên, thứ tự, cột và tiêu đề cột giống hệt trước khi sửa. Có ca selftest so với danh sách chuẩn ghi trong ca. (đã so bằng script trên bản copy: giống; ca selftest chưa chạy)
- [ ] Tài khoản không phải admin: tab bị ẩn theo quyền và cột giá nhập vẫn như cũ. Có ca selftest. (đã so bằng script: giống; ca selftest chưa chạy)
- [ ] Build không lỗi, không thêm cảnh báo; selftest 0 lỗi; mỗi file `.cs` không quá 500 dòng. (build và số dòng đạt; selftest chưa chạy)

## Kế hoạch
1. Đo `LoadTabs` trước khi sửa, ghi số vào `AGY-NOTES.md`.
2. Sửa `Kazuko_FnB.Data/DetailRepository*.cs`; chỉ đụng `Controls/DetailTabsHost.cs` nếu phải dựng cột trễ.
3. Thêm ca selftest, đo lại.

## Rủi ro
- Dựng cột trễ đổi thời điểm lỗi đọc xuất hiện; lỗi một tab vẫn không được làm hỏng màn.
- Đo thời gian phụ thuộc tải máy; ca đỏ sát ngưỡng thì chạy lại tối đa 2 lần trước khi kết luận.
