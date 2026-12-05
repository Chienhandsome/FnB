# Giao diện — Hóa đơn điện tử phần chung

Quay lại [`index.md`](index.md). Luật nghiệp vụ ở [`nghiep-vu.md`](nghiep-vu.md); mục nào dưới đây dẫn `§` là của file đó.

Chung: màu, cỡ chữ theo design token và `ThemeManager`; hộp thoại kế thừa `ThemedDialog`, nút theo [`../style-chung.md`](../style-chung.md); ở 125% DPI, màn hình 1366×768 hộp cao không quá 728 px, không cuộn dọc; ô và nút đủ lớn để bấm cảm ứng.

## 1. Menu và Truy cập nhanh

- Nút menu **HĐĐT** (giữ vị trí trước "Nhân sự") xổ 2 mục: **Danh sách hóa đơn điện tử**, **Cấu hình kết nối**. Bỏ 6 mục tên nhà cung cấp hiện có (`Shell/ExtraMenu.cs`); MISA, FPT chuyển vào hộp chọn nhà cung cấp (sửa đổi 1).
- Thẻ "Hóa đơn điện tử" ở Truy cập nhanh: cùng 2 mục.
- "Cấu hình kết nối" chỉ hiện với `ISADMIN = 1` (§7).

## 2. Tab "Cấu hình kết nối"

- Bên trái: danh sách cửa hàng (`DCUAHANG` đang dùng); không chia cửa hàng thì một dòng "Tất cả". Cạnh tên: nhà cung cấp đang dùng hoặc "Chưa cấu hình".
- Bên phải, theo cửa hàng đang chọn:
  - **Nhà cung cấp**: hộp chọn MobiFone, VNPT, Viettel, Bkav, EasyInvoice, MISA, FPT (+ Giả lập khi chạy `--hddt-gia-lap`). Bên chưa có lớp kết nối thật hiện "(chưa hỗ trợ)" và không lưu được ở trạng thái Đang dùng.
  - **Môi trường**: Thử / Thật. Chọn Thật hiện nhãn đỏ "Hóa đơn phát hành thật, gửi cơ quan thuế".
  - Các ô riêng của nhà cung cấp, dựng theo `Fields` ([`nha-cung-cap.md`](nha-cung-cap.md) §1); ô bí mật hiện `●●●` (§9).
  - Một dòng hướng dẫn ngắn theo nhà cung cấp (ví dụ Viettel: "Bật cho phép gọi API trên trang Viettel trước").
  - **Kiểm tra kết nối**: gọi `TestConnection`, hiện kết quả ngay dưới nút.
  - **Dải ký hiệu**: nút "Lấy danh sách" rồi chọn một dòng (ký hiệu, mẫu số).
  - **Thuế suất mặc định**: 0%, 5%, 8%, 10%, Không chịu thuế, Không kê khai nộp thuế. Chú thích: "Dùng khi bill không cộng thuế; giá bán coi là đã gồm thuế".
  - **Đang dùng** (ô chọn).
  - Nút **Lưu**, **Hủy thay đổi**.
- Lưu khi Đang dùng mà chưa kiểm tra kết nối thành công hoặc chưa chọn dải ký hiệu: báo và không lưu.
- **Nhóm được xuất HĐĐT** (sửa đổi 1): dưới danh sách cửa hàng bên trái, danh sách ô chọn các nhóm người dùng (`SGROUPUSER` đang dùng), nút **Lưu quyền**. Áp chung mọi cửa hàng. Chú thích: "Admin luôn được. Không chọn nhóm nào = chỉ admin."

## 3. Tab "Danh sách hóa đơn điện tử"

- Thanh lọc: Từ ngày, Đến ngày (mặc định hôm nay), Cửa hàng, Trạng thái (Tất cả, Chưa xuất, các trạng thái §2), ô tìm (số bill, số HĐĐT, tên/MST người mua), nút Tải lại.
- Lưới, mỗi dòng một bill đã thanh toán trong kỳ (kể cả chưa xuất); bill đã hủy nhưng có HĐĐT vẫn hiện:

| Cột | Nguồn |
|---|---|
| Ngày | `TDONHANG.NGAY` |
| Số bill | `SOHD` |
| Bàn | tên bàn |
| Tổng tiền | `TONGCONG` |
| Trạng thái | §2; dòng "Bill đã đổi" (§6) tô nền cảnh báo theo token |
| Ký hiệu, Số HĐ, Mã CQT | `HDDT_HOADON` |
| Người mua | tên đơn vị hoặc tên người mua, "Khách lẻ" nếu trống |
| Nhà cung cấp | |
| Lỗi | lỗi cuối, rê chuột xem đủ |

- Nút (bật/tắt theo trạng thái dòng chọn, §2, và quyền §7): **Xuất HĐĐT**, **Kiểm tra lại**, **Gửi tiếp**, **Tải PDF** (lưu vào thư mục người dùng chọn, nhớ thư mục trong phiên chạy app, rồi mở file), **Lập HĐ thay thế** (sửa đổi 1, chỉ bật khi dòng `Thành công` + "Bill đã đổi"), **Đánh dấu bỏ** (admin, bắt nhập lý do), **Nhật ký** (xem `HDDT_NHATKY` của dòng).
- Người không có quyền xuất: thấy lưới và nút Nhật ký; các nút còn lại mờ, rê chuột "Bạn chưa được cấp quyền xuất hóa đơn điện tử".
- Cột thêm (sửa đổi 1): **Loại** (Gốc / Thay thế); dòng thay thế ghi "Thay thế cho <ký hiệu> số <số>" ở cột Lỗi khi không có lỗi.
- Chưa có kết nối nào: lưới vẫn hiện bill, thanh trên có dòng "Chưa cấu hình kết nối hóa đơn điện tử" và liên kết mở tab Cấu hình (admin).
- Dòng tổng cuối lưới: số bill, số đã thành công, tổng tiền đã xuất.

## 4. Hộp "Xuất hóa đơn điện tử"

- Tiêu đề: "Xuất HĐĐT — bill <SOHD>". Dòng trên: nhà cung cấp, ký hiệu, môi trường (Thật: nhãn đỏ).
- Nhóm **Người mua** (§4.2): ô chọn "Khách lẻ" (bỏ chọn mới nhập được), Tên người mua, Tên đơn vị, Mã số thuế, CCCD, Địa chỉ, Email, Điện thoại, Mã ĐVQHNS. Hai cột cho gọn.
- Nhóm **Tiền** (chỉ đọc, §5): bảng dòng (tên, SL, tiền trước thuế, thuế) và ba ô Tổng trước thuế, Tiền thuế (thuế suất), **Tổng thanh toán** (đậm, bằng `TONGCONG`).
- Nút **Xuất** (cam), **Đóng**. Khi đang gửi: nút mờ, hiện "Đang gửi… (tối đa 90 giây)", không đóng được hộp.
- Xong: thay nhóm Tiền bằng kết quả (trạng thái, số HĐ, mã CQT hoặc lỗi), hiện nút **Tải PDF**.

## 4a. Hộp "Lập hóa đơn thay thế" (sửa đổi 1)

- Dùng lại hộp §4, tiêu đề "Lập HĐ thay thế — bill <SOHD>". Dòng trên thêm: "Thay thế cho <ký hiệu> số <số> ngày <ngày>, tổng cũ <tiền>".
- Ô **Lý do thay thế** (bắt buộc) dưới nhóm Người mua; người mua điền sẵn từ hóa đơn cũ.
- Nhóm Tiền tính theo bill hiện tại; dòng tổng ghi thêm "chênh lệch so với hóa đơn cũ: ±<tiền>".
- Nút **Lập thay thế** (cam), **Đóng**. Bấm Lập thay thế hỏi xác nhận "Hóa đơn cũ sẽ bị thay thế và không còn giá trị. Tiếp tục?". Đang gửi và kết quả như §4.

## 5. Quản lý bán hàng

- Thêm nút **Xuất HĐĐT** trên thanh nút của `SalesManageView` cho bill đang chọn, mở hộp §4. Không có quyền (§7) thì mờ; bill không đủ điều kiện (§4.1) thì bấm vào báo lý do (sửa đổi 1: không dò điều kiện mỗi lần chọn dòng).
- Cảnh báo khi bấm Cập nhật / Hủy phiếu bill đã xuất (§6): hộp xác nhận, nút **Tiếp tục** / **Thôi** (dùng `Msg.Confirm` tới khi xong ST3 hộp thông báo theo theme).
