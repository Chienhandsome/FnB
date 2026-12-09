# Brief: Order từ xa qua điện thoại / iPad

- Spec `docs/specs/order-tu-xa/`: Chiến duyệt 08/12/2026, Q1–Q6 theo đề xuất (Q1 VietQR vào đợt 3). Commit spec `39148c3`.
- **Đợt 1 đã push `ebe4622`** (agy, 1 vòng, issue #91): server HttpListener trong app (cổng 8686, `remote-order.dat`),
  phiên/mã kết nối/khóa IP/chống gửi trùng, bộ sinh QR tự viết (`QrEncoder`, v1–10 mức M), web app đăng nhập + sơ đồ bàn
  chỉ xem, tab "Từ xa" (bật/tắt, cổng, chọn IP, Cài đặt mạng qua UAC, Kiểm tra, Đổi mã, Hướng dẫn, lưới thiết bị + Ngắt).
  Thêm `BillTotal` vào `ServiceTableInfo` (cột `TONGCONG` trong `LoadTables`).
- Kiểm: đọc đủ diff, build đạt, Test-Rules đạt. Không chạy selftest. QR đối chiếu chuẩn, **chưa quét thử bằng điện thoại**.
- Chưa kiểm (cần Chiến bấm thử trên bản sao DB): Cài đặt mạng, quét QR thật, đăng nhập từ điện thoại, bố cục tab ở 125/150% DPI.
- **Đợt 2a đã push `afb0a5b`** (agy, 1 vòng, issue #92): mở/giữ/gia hạn/nhả bàn, thực đơn (tìm không dấu, ảnh nhóm),
  thêm/sửa/xóa dòng, ghi chú nhanh, mật khẩu giảm đồ, Gửi bếp in ở máy quầy (`RemoteOrderHost` → `Control.Invoke`),
  nhãn "Chưa gửi bếp" (`TableService.LoadKitchenPendingItems`), máy quầy tự nạp lại bàn (`RemoteOrderHost.TableChanged`),
  lưu vết máy "Từ xa: <IP>" (`ActivityLogger.DefaultDevice`). Bảng lệnh API ↔ hàm service: issue #92 / `_tmp/order-tu-xa-d2a/AGY-NOTES-r1.md`.
  Claude sửa: Gửi bếp kiểm `billId` đúng bill đang mở của bàn.
- Cần biết: khóa bàn chỉ có khi bật `HeThongChayNhieuMayTram`; chưa có ảnh món (chỉ ảnh nhóm).
- Chưa kiểm (Chiến bấm thử): gọi món/Gửi bếp từ điện thoại thật, in bếp thật, nhiều máy cùng ghi (R1).
- **Đợt 2b đã push `2d0e15b`** (agy, 1 vòng có 1 lần dừng vì lệnh shell bị chặn, issue #93): chuyển bàn, gộp bàn, chuyển món
  từ điện thoại (`/api/table/move|merge`, `/api/line/transfer`, câu xác nhận qua `/api/transfer/confirm`), nút In QR
  (80 mm/A4, `RemoteQrPrinter`), đóng app khi server chạy hỏi Thu xuống khay/Thoát hẳn/Hủy (`MainForm.Remote.cs`).
- Chưa kiểm (đợt 2b): thao tác chuyển/gộp trên điện thoại thật, in QR thật, thu xuống khay rồi Gửi bếp.
- **Đợt 3 đã push `4e05597`** (agy, 1 vòng, issue #94): thanh toán tiền mặt/chuyển khoản (`/api/pay/prepare|execute` →
  `PreparePayment`/`ExecutePayment`, không ConfirmDebt/ConfirmDateTransfer), các ca "tại quầy", in hóa đơn ở máy quầy,
  VietQR (`VietQrPayload`, file `vietqr-accounts.dat` cạnh DATA.FDB, hộp "Tài khoản VietQR" có Xem thử 1.000 đ).
  Claude sửa: số phải trả trên web làm tròn lên. Hết phạm vi spec (3 đợt).
- Chưa kiểm (đợt 3): thanh toán thật, in hóa đơn thật, quét QR test bằng app ngân hàng, các ca "tại quầy".
- Điểm yếu ghi trong issue #91: CSS dự phòng màu cứng; làm tươi 5 s giữ phiên sống mãi; khóa sai mật khẩu theo IP chung NAT.
- R1: lệnh ghi điện thoại đã tuần tự qua một khóa; chưa đo thật với nhiều máy.
