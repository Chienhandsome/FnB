# Màn hình phụ — nghiệp vụ

Mục lục spec: [`index.md`](index.md). Giao diện: [`giao-dien.md`](giao-dien.md).

## 1. Cấu hình

### 1.1. Khóa `SCONFIG` có sẵn (không thêm, không đổi)

| Khóa | Nhóm | Dùng |
|---|---|---|
| `CoManHinhPhu` (30 = bật) | Cảm ứng | Bật **cửa sổ** màn hình phụ ở màn 2 của máy quầy. Không ảnh hưởng trang web (bật riêng, §4). |
| `LogoManHinhPhu` (ảnh) | Cảm ứng | Logo trên màn hình phụ (cả cửa sổ và web). Trống thì không hiện ô logo. |
| `CompanyName`, `CompanyAddress`, `CompanyPhone` | Thông tin chung | Tên, địa chỉ, điện thoại quán. Như app gốc `ManHinhPhuTs.Init`. |
| `CoCayHienThiGia` (30 = bật) | Thiết bị khác | Bật cây hiển thị giá (§6). |
| `CongSuDung` (chữ, vd `COM3`) | Thiết bị khác | Cổng COM của cây giá. |
| `CayHienThiGia1Dong` (30 = 1 dòng) | Thiết bị khác | Kiểu cây giá. |

Các ô này đã hiện ở Cấu hình toàn hệ thống; spec không đổi nhãn hay nhóm.

### 1.2. Cài đặt mới — file `customer-display.dat` cạnh `DATA.FDB`

Không thêm khóa `SCONFIG` (giữ CSDL dùng chung với app gốc). Lưu JSON như `vietqr-accounts.dat`:

| Mục | Mặc định | Ghi chú |
|---|---|---|
| Câu chào | `Xin kính chào quý khách!` | ≤ 80 ký tự |
| Lời cảm ơn | `Cảm ơn quý khách, hẹn gặp lại!` | ≤ 80 ký tự |
| Số giây hiện lời cảm ơn | 5 | 0–30; 0 = về màn chờ ngay |
| Hiện tên quán / địa chỉ / điện thoại / logo | bật cả 4 | 4 ô tích riêng (như KZPOS) |
| Bật trang web màn hình phụ | tắt | §4 |
| Khóa truy cập web, danh sách thiết bị | — | §4 |

File hỏng/thiếu → dùng mặc định, không báo lỗi chặn.

## 2. Trạng thái hiển thị

Mỗi máy quầy giữ **một** trạng thái màn hình phụ (trong bộ nhớ), đẩy cho cửa sổ màn 2 và (nếu máy này chạy máy chủ LAN) cho trang web.

| Trạng thái | Hiện gì |
|---|---|
| **Chờ** | Logo/tên/địa chỉ/điện thoại (theo ô tích) + câu chào. Lúc mở app và khi chưa có bill nào được đẩy. |
| **Bill** | Thông tin quán (gọn) + bàn + danh sách món + tổng tiền (§3). Có VietQR khi đủ điều kiện (§5). |
| **Cảm ơn** | Lời cảm ơn + tổng đã thanh toán, trong N giây (§1.2) rồi về **Chờ**. |

Chuyển trạng thái — giữ đúng mốc của app gốc (bill chỉ sang khi bấm Thanh toán):

| Sự kiện ở máy quầy | Chuyển sang |
|---|---|
| Bấm **Thanh toán** (F11, nút) hoặc **Thanh toán chung** và hộp thanh toán mở được | **Bill** |
| Đổi số tiền chuyển khoản / tài khoản ngân hàng trong hộp thanh toán | **Bill** (vẽ lại VietQR) |
| Hộp thanh toán đóng, thanh toán **thành công** | **Cảm ơn** → **Chờ** |
| Hộp thanh toán đóng **không** thanh toán (Thoát/Esc) | **Chờ** (tương đương app gốc xóa trắng khi Thoát bill) [mặc định Claude] |
| Sửa bill đã thanh toán (mở lại hộp thanh toán) | Như bấm Thanh toán |

Thêm/sửa/xóa món, đổi bàn **không** đẩy bill (Chiến chọn như app gốc). Lỗi khi vẽ màn hình phụ không được làm hỏng thanh toán: mọi lỗi bị nuốt và ghi `firebird.log`/log app như các luồng nền khác.

## 3. Dữ liệu bill hiển thị

Lấy từ chính bill/khung thanh toán vừa mở, **không tính lại tiền**:
- **Bàn:** tên bàn (+ khu vực). Thanh toán chung: tên các bàn nối bằng dấu phẩy.
- **Món:** theo thứ tự trên quầy; mỗi dòng tên món, SL, đơn giá, thành tiền; ghi chú món (chữ nhỏ dưới tên); dòng con combo thụt vào (`↳`), quà khuyến mãi có tag `[KM]` — cùng cách hiện ở quầy (`ServiceOrderView.Render`). Thanh toán chung: món các bill nối tiếp, mỗi bill một dòng tiêu đề tên bàn.
- **Tổng:** Tiền hàng, Giảm giá (tỷ lệ % và tiền; ẩn cả dòng nếu = 0), **Tổng cộng** = số phải trả hiện ở hộp thanh toán (đã gồm phí dịch vụ, thuế, trừ đặt cọc nếu có). App gốc chỉ có 4 số này; phí dịch vụ/thuế/đặt cọc nếu ≠ 0 thì thêm dòng riêng trên Tổng cộng [mặc định Claude].
- Số tiền định dạng `#,##0` dấu chấm ngăn nghìn, như in hóa đơn.
- Người dùng thiếu quyền xem giá (`XemDonGiaTrongHoaDonBanHang`) không mở được Thanh toán nên không phát sinh trường hợp ẩn giá.

## 4. Trang web màn hình phụ

- Dùng lại máy chủ LAN `RemoteOrderServer` (như KDS). Đường dẫn `/cd/` (trang), `/cd/api/state`, `/cd/api/logo`, `/cd/api/qr` (ảnh PNG VietQR đang hiện).
- **Ghép thiết bị:** giống KDS — khóa truy cập riêng của màn hình phụ (khác khóa Order từ xa và KDS), mã QR/đường dẫn ở hộp Màn hình phụ; thiết bị mở link → nhận token (header `X-Cd-Token`), lưu `localStorage`; Thu hồi, Đổi khóa ở máy quầy; khóa IP sai nhiều lần bằng `RemoteIpLockout`. Lưu thiết bị trong `customer-display.dat`, token chỉ lưu băm SHA-256.
- **Cập nhật:** trang hỏi `/cd/api/state?v=<phiên bản>` mỗi **1 giây**; máy chủ trả `304`/rỗng nếu không đổi. Mất kết nối > 5 giây → dải "Mất kết nối" nhỏ ở góc, vẫn giữ nội dung cũ; nối lại tự hết.
- Chỉ phát trạng thái của **máy đang chạy máy chủ LAN**. Máy quầy khác chỉ có cửa sổ màn 2 (Q1).
- Trang chỉ đọc: không nút bấm nghiệp vụ nào.

## 5. VietQR trong lúc thanh toán

- Hiện khi đang ở **Bill**, ô **Chuyển khoản > 0** và tài khoản ngân hàng đang chọn có cấu hình VietQR hợp lệ (`VietQrAccountStore.FindConfigured`, cài ở Order từ xa ▸ Tài khoản VietQR).
- Số tiền = ô Chuyển khoản (làm tròn lên đồng như `VietQrPayload.RoundUpVnd`); nội dung = số/tên bill (`VietQrPayload.SanitizeContent`), như thanh toán VietQR của Order từ xa.
- Kèm chữ: tên ngân hàng (BIN), số tài khoản, số tiền. Không có cấu hình → không hiện QR, không báo lỗi trên màn khách.
- Màn hình phụ **không** xác nhận đã nhận tiền; thu ngân vẫn tự bấm thanh toán như hiện nay.

## 6. Cây hiển thị giá (cổng COM) — y như app gốc

Chỉ chạy khi `CoCayHienThiGia` = 30 và `CongSuDung` không trống. Mỗi lần ghi: mở cổng, ghi, đóng; mọi lỗi bị nuốt (không báo, không chặn bán hàng), như app gốc.

| Kiểu | Cổng | Khi nào | Ghi gì |
|---|---|---|---|
| **2 dòng** (`CayHienThiGia1Dong` ≠ 30) | 9600, 8N1 | Thêm món vào bill ở quầy | Xóa màn (ký tự 12); dòng 1 = tên món bỏ dấu, IN HOA, cắt 19 ký tự; dòng 2 (sau CR) = `SLxGiá=Tiền` (số kiểu `#,##0`, SL bỏ số 0 thừa) |
| 2 dòng | 9600 | Bấm Thanh toán | `THANH TOAN` / tổng cộng |
| **1 dòng** (= 30) | 2400, 8N1 | Mỗi lần tổng bill được tính lại (thêm/sửa/xóa món, giảm giá) và bấm Thanh toán | `ESC @` rồi tổng tiền dấu chấm ngăn nghìn, căn phải đủ 8 chữ số; quá 8 chữ số thì lấy 8 chữ số đầu (giữ quirk app gốc) |

Bỏ dấu: chuẩn hóa FormD, bỏ dấu kết hợp, `đ/Đ` → `d/D` (như `LoaiBoDauTiengViet`). Ghi cổng chạy nền, không làm chậm thao tác quầy; ghi chồng thì lần sau thắng.
