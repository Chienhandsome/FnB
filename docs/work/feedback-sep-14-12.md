# Feedback sếp 14/12/2026: chốt và bàn giao

Base `b227e5a`. 23 ý (20 ý đầu + 3 ý bổ sung), Chiến trả lời ngày 14/12. Mọi spec dưới **CHỜ CHIẾN DUYỆT**; nghiệp vụ trong spec là câu trả lời của Chiến, không đoán.

## Bảng ý → spec
| # | Ý sếp | Chốt | Spec |
|---|---|---|---|
| 1 | Đăng nhập xong thấy desktop | Giữ cửa sổ tới khi MainForm vẽ xong | `specs/fb1412-sua-nho.md` S1 |
| 2 | Từ xa vào HĐĐT | Thẻ HĐĐT ở trang chủ: Từ xa thay "Danh mục hóa đơn hủy" (HĐ hủy vẫn ở menu) | S9 |
| 3 | Sửa trang chủ | **Chiến tự làm** (sát khoảng cách, màu chữ, bố cục, thẻ, ô số liệu, banner) | — |
| 4a | Nút Xóa trên thanh cây | Mọi cây trái, chỉ bật khi xóa được | S6 |
| 4b | Thùng rác | Có lại **mọi danh mục**, quyền như gốc | `specs/thung-rac-danh-muc.md` |
| 5 | Enter sang ô tiếp; mở hộp về ô đầu | Enter ở ô cuối = Lưu | S2 |
| 6a | Ô nhập lưới rõ hơn | Mọi lưới nhập liệu | S7 |
| 6b | Trùng tên bàn giữa lầu | Được trùng khác khu vực, chặn trong khu vực; báo cáo gộp theo mã bàn | `specs/trung-ten-ban-khu-vuc.md` |
| 7 | Xuất Excel hỏi mở file | Mọi đường xuất | S3 |
| 8 | Cấu hình toàn hệ thống | Xuống cuối menu Quản trị; Lưu là đóng; ô tìm debounce | S4 |
| 9 | Tách hàng nghìn lúc gõ | Hiện `1.000.000` ngay khi đang focus; phẩy là thập phân | S5 |
| 10 | Danh mục ĐVT | Như app gốc | `specs/danh-muc-don-vi-tinh.md` |
| 11, 22 | Bảng chọn giá xấu | Nút căn giữa, màu đẹp hơn | `specs/fb1412-giao-dien.md` G1 |
| 12 | Âm kho | **Chỉ theo từng kho** (ô trên hộp kho), bỏ ô toàn hệ thống | `specs/am-kho-theo-kho.md` |
| 13 | Lý do thu chi ảnh hưởng định phí | Đã có, chỉ lưu ý | — |
| 14 | Màn nhập kho đẹp hơn | Theo style v8, mẫu cho Chiến duyệt trước | G2 |
| 15 | MST; HTTT phiếu nhập | MST ở **NCC**, tự tra VietQR (chi nhánh lấy cơ sở chính); HTTT **gác** | `specs/mst-nha-cung-cap.md` |
| 16 | Quét CCCD nhân viên | Mã QR, chỉ máy quét 2D (không webcam) | `specs/quet-cccd-nhan-vien.md` |
| 17 | Tách bill (ra bàn riêng) | Chuyển món sang bàn đích (trống hoặc có khách), giữ đơn giá; giảm bill và tạm ứng ở lại bàn gốc; tách hết được (như Chuyển/Gộp bàn, trừ khi có tạm ứng); có cả order từ xa. Tham chiếu KZPOS | `specs/tach-ban.md` |
| 18 | Ảnh login | **Chiến tự làm** | — |
| 19 | Ô bàn nhỏ + tổng tiền | Cỡ cố định không dãn; hiện tổng tiền bill | S8 |
| 20 | Dùng data cũ | `DATA.FDB` POS TAP: kiểm + tự nâng cấp cột khi mở | `specs/nang-cap-csdl-va-du-lieu-pos-tap.md` |
| 21 | Thanh toán từng đơn còn nợ | Trả nợ **NCC** theo từng phiếu nhập (khách đã có); xuất trả chọn phiếu nhập gốc (cột mới `TDONHANGGOCID`) | `specs/tra-no-ncc-theo-phieu.md` |
| 23 | Từ xa lỗi trên máy khác | Bật được, điện thoại cùng mạng không vào; mở tường lửa mọi profile, chỉ LAN | `specs/tu-xa-may-khac.md` |

## Đổi chốt cũ (người làm phải sửa docs liên quan khi code)
- Thùng rác: đảo chốt 07/12 (nhân viên) và 21/11 (menu chọn món).
- Âm kho: đảo chốt 26/11 (cấu hình toàn hệ thống) và Q2 `danh-muc-kho-hang`.
- Cấu trúc DB: lần đầu **thêm cột vào DATA.FDB** (MST, CCCD, `TDONHANG.TDONHANGGOCID`). Sửa câu "không đổi cấu trúc" trong `CLAUDE.md` phải trình diff cho Chiến.

## Thứ tự làm đề xuất
1. `fb1412-sua-nho.md` S1→S9 (mỗi mục một patch).
2. `tu-xa-may-khac.md` (lỗi đang gặp ở máy khách).
3. `fb1412-giao-dien.md` G1; G2 sau khi Chiến duyệt mẫu.
4. `am-kho-theo-kho.md`, `trung-ten-ban-khu-vuc.md`.
5. `nang-cap-csdl-va-du-lieu-pos-tap.md` → `mst-nha-cung-cap.md` → `quet-cccd-nhan-vien.md`.
6. `tra-no-ncc-theo-phieu.md` (còn đối chiếu app gốc Q2); `tach-ban.md` (desktop + cảm ứng trước, order từ xa sau).
7. `danh-muc-don-vi-tinh.md` → `thung-rac-danh-muc.md` (cùng phải mở app gốc; thùng rác nặng nhất).
