# Nghiệp vụ — KDS theo trạm

Quay lại [`index.md`](index.md). Ký hiệu `Trạm §n` = [`../tram-che-bien/nghiep-vu.md`](../tram-che-bien/nghiep-vu.md) §n.
Mục ghi **[mặc định Claude]** là Claude tự chọn, Chiến xem lại khi duyệt.

## 1. Chế độ của trạm

- Thêm cột `HIENTHI` vào `TR_TRAM`: 0 = **In giấy** (mặc định, như hiện nay), 1 = **Màn hình**, 2 = **In giấy + Màn hình**. Nâng `SchemaVersion` của `DATA_TRAM.FDB`, `ALTER TABLE` khi mở file; trạm cũ đọc ra In giấy.
- Màn hình: F10 **không in** phiếu cho trạm đó nhưng vẫn ghi `TINCHEBIEN` như đã in (để lần F10 sau chỉ gửi phần mới, Trạm §4). Không cần máy in; trạm Màn hình không báo lỗi thiếu máy in.
- Trạm ngừng dùng: không in, không lên màn (như Trạm §2).

## 2. Dữ liệu món KDS (bảng `TR_KDS_MON` trong `DATA_TRAM.FDB`)

Một dòng mỗi **lần gửi** một món tới một trạm:

| Nội dung | Ghi chú |
|---|---|
| `ID`, `TRAMID` | |
| Nguồn | 0 = Bàn (F10/Gửi bếp), 1 = AppFood |
| `TDONHANGID` hoặc mã đơn AppFood | Tham chiếu, không ràng buộc khóa ngoại |
| Nhãn chỗ | Bàn: tên bàn + khu vực; AppFood: tên nền tảng + mã ngắn |
| `DMATHANGID`, tên món, ĐVT, số lượng | Tên như phiếu chế biến (`TENHANG`) |
| Ghi chú món | Ghi chú dòng ([`../ghi-chu-dong-mon.md`](../ghi-chu-dong-mon.md)) |
| Trạng thái (§4), số lượng đã hủy, cờ "hủy chưa xác nhận" | |
| Giờ gửi, giờ đổi trạng thái cuối, người gửi | |

Không ghi `DATA.FDB`. Đọc tên bàn/khu vực/ảnh món từ `DATA.FDB` lúc gửi trang (ảnh: `DMATHANG.ANH`).

## 3. Ba nguồn ghi món

1. **F10 ở máy quầy** (`KitchenPrintCoordinator`): sau khi tính phần cần in theo trạm (Trạm §4), với mỗi trạm có `HIENTHI` = 1 hoặc 2: dòng dương → thêm `TR_KDS_MON`; dòng âm (giảm/hủy món đã gửi) → xử lý hủy (§5). Ghi KDS **cùng lúc** ghi `TINCHEBIEN` của trạm đó; trạm In giấy + Màn hình mà in lỗi thì vẫn lên màn và vẫn ghi `TINCHEBIEN` **[mặc định Claude]** (bếp đã thấy món, không gửi lại lần sau).
2. **Gửi bếp từ điện thoại** (Order từ xa): đi qua cùng `KitchenPrintCoordinator` nên tự có.
3. **AppFood**: đơn chuyển **Đã nhận** (bấm tay, tự nhận, P1 §5): mỗi dòng đã ánh xạ → nhóm → trạm như món bàn. Dòng chưa ánh xạ không lên màn (đã in máy mặc định theo P1). Đơn bị Hủy sau khi nhận → hủy các món đó trên màn (§5).

Ghi KDS lỗi (file phụ không mở được): F10 vẫn in như cũ, báo một lần "Không gửi được lên màn hình bếp: …" **[mặc định Claude]**.

## 4. Trạng thái món

Theo KZPOS:

| Trạng thái | Nghĩa | Chạm thẻ → |
|---|---|---|
| Đang chờ | Vừa gửi, bếp chưa nhận | Chuẩn bị |
| Chuẩn bị | Bếp đã nhận, đang soạn | Đang chế biến |
| Đang chế biến | Đang nấu/pha | Xong |
| Xong | Đã làm xong (ẩn khỏi lưới, xem ở "Đã xong") | (không) |
| Hủy | Món bị hủy toàn bộ (§5) | (không) |

- Chạm thẻ chuyển một bước. Nút **Xong ngay** trên thẻ bỏ qua các bước giữa. **Hoàn tác** trong 10 giây sau mỗi lần chạm (chạm nhầm trên màn cảm ứng) **[mặc định Claude]**.
- Từ "Đã xong" có thể **Trả lại** về Đang chế biến (làm lại món).
- Mọi đổi trạng thái ghi giờ và thiết bị; không ghi `ACTIVITYLOG` của `DATA.FDB`.
- Thứ tự thẻ: cũ trước (giờ gửi), món hủy chưa xác nhận luôn đầu.
- Nhiều thiết bị cùng mở một trạm: chạm ở máy nào cũng cập nhật mọi máy; hai máy chạm cùng lúc thì lần ghi sau thắng nếu vẫn hợp lệ, không hợp lệ thì bỏ (thẻ tự nạp lại).

## 5. Hủy và giảm món

- F10 có dòng âm (thu ngân giảm số lượng / xóa món đã gửi, Trạm §4): trừ vào các dòng KDS **cùng bill, cùng trạm, cùng mặt hàng và ghi chú**, mới nhất trước.
  - Dòng đang ở **Đang chờ**: trừ thẳng số lượng; về 0 thì xóa khỏi màn (bếp chưa làm, không cần báo) **[mặc định Claude]**.
  - Dòng đã **Chuẩn bị/Đang chế biến/Xong**: ghi số lượng đã hủy, bật cờ **hủy chưa xác nhận**; thẻ đỏ nhấp nháy "HỦY n", chuông hủy lặp mỗi 10 giây tới khi bếp bấm **Đã nhận hủy**. Hủy hết số lượng → trạng thái Hủy sau khi xác nhận.
- Chuyển bàn / gộp bàn: đổi nhãn chỗ các dòng chưa Xong sang bàn mới (theo `TDONHANGID` mới) **[mặc định Claude]**.
- Thanh toán bill: không đổi gì trên màn (món vẫn phải làm xong, ví dụ quán trả trước).
- Hủy cả bill (`TableService.Cancel`): như hủy từng món còn chưa Xong.

## 6. Dọn dẹp

- Món Xong ẩn khỏi lưới, còn trong "Đã xong" **30 phút**.
- Món chưa Xong quá **12 giờ** (quên bấm) tự chuyển Xong lúc mở app hoặc mỗi giờ, ghi "tự dọn" **[mặc định Claude]**.
- Dòng cũ hơn **30 ngày** xóa khỏi `TR_KDS_MON` khi mở app.

## 7. Máy chủ và thiết bị

- Dùng chung `RemoteOrderServer` (cùng cổng, cùng "Cài đặt mạng" của Order từ xa). Thêm nhóm đường dẫn `/kds/…` (trang + API JSON). Máy chủ phải đang chạy thì KDS mới dùng được; bật KDS ở máy quầy tự bật máy chủ.
- **Ghép thiết bị:** máy quầy hiện mã QR/đường dẫn KDS có khóa truy cập riêng của KDS (khác khóa Order từ xa); thiết bị mở link → chọn trạm → nhớ trạm trên thiết bị (`localStorage`). Thu hồi thiết bị ở máy quầy. Áp `RemoteIpLockout` như Order từ xa.
- Thiết bị KDS **không** đăng nhập tài khoản nhân viên và **chỉ** đọc món của trạm và đổi trạng thái món; không gọi API bán hàng.
- Cập nhật: trang hỏi máy chủ mỗi **2 giây** (chạy được trên trình duyệt TV cũ); máy chủ trả "không đổi" khi không có gì mới **[mặc định Claude]**.
- Mất kết nối tới máy quầy: trang hiện dải đỏ "Mất kết nối máy quầy — món mới sẽ không hiện", giữ thẻ đang có, tự nối lại.
- Mở trên chính máy quầy (màn hình thứ 2): nút "Mở màn hình bếp trên máy này" mở trình duyệt mặc định tới địa chỉ `localhost`.
