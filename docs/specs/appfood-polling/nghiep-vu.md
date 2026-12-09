# Nghiệp vụ — AppFood polling

Quay lại [`index.md`](index.md). Ký hiệu `P1 §n` = [`../appfood/nghiep-vu.md`](../appfood/nghiep-vu.md) §n.
Mục ghi **[mặc định Claude]** là Claude tự chọn, Chiến xem lại khi duyệt.

## 1. Cấu hình (bảng `AF_KETNOI`, mỗi dòng một nền tảng × cửa hàng)

Thêm cột (nâng phiên bản schema `_APPFOOD.FDB`, `ALTER TABLE` khi mở file):

| Nội dung | Ghi chú |
|---|---|
| Tên tài khoản / cửa hàng trên hãng | Chỉ để hiển thị |
| Merchant ID (mã cửa hàng trên hãng) | Bắt buộc khi Tự động |
| Client ID, Client Secret | Secret mã hóa DPAPI như P1 §7 |
| Tham số riêng của hãng (JSON) | Ô dựng theo `Fields` của lớp hãng, như HĐĐT |
| Chu kỳ hỏi (giây) | Mặc định **20**, tối thiểu 10, tối đa 120 **[mặc định Claude]** |
| Tự nhận đơn (bật/tắt), thời gian chờ (giây) | Mặc định tắt, 30 giây (như KZPOS) |
| Mốc đồng bộ | Giờ/con trỏ hãng trả về ở lần hỏi thành công gần nhất (§3) |
| Trạng thái kết nối, lỗi gần nhất, giờ hỏi thành công gần nhất | Do luồng nền ghi |

- Chế độ (cột `CHEDO` có sẵn): **Thủ công** (P1) / **Tự động**. Tự động chỉ chọn được khi nền tảng có lớp nối thật (hoặc Giả lập khi bật cờ dev) và **Kiểm tra kết nối** thành công. Chỉ admin sửa (P1 §7).
- Đơn nhập tay vẫn dùng được ở cả hai chế độ (đơn hãng bỏ sót, hãng lỗi).

## 2. Lớp giao tiếp

Mở rộng `IAppFoodProvider` (P1 §6); lớp cũ (`ManualProvider`) trả "không hỗ trợ" cho hàm mới:

| Hàm | Việc |
|---|---|
| `Fields` | Ô cấu hình riêng của hãng |
| `TestConnection(cfg)` | Xác thực, đọc tên cửa hàng; không đổi gì phía hãng |
| `FetchOrders(cfg, mốc)` | Trả đơn mới **và** đơn đã đổi từ `mốc`, kèm mốc mới. Hãng chỉ có "đơn đang mở" thì trả danh sách đó |
| `Confirm / Reject(lý do) / MarkReady / Complete / Cancel(lý do)` | Đẩy trạng thái lên hãng (P1 có sẵn, nay có `cfg`) |

- Kết quả có ba loại như HĐĐT: Thành công, Lỗi chắc chắn, Không rõ (hết giờ/mất mạng). Thời gian chờ mỗi lần gọi 30 giây **[mặc định Claude]**.
- Lớp hãng tự ánh xạ trạng thái gốc sang 7 trạng thái của P1 §2, giữ trạng thái gốc và JSON gốc (`AF_DONHANG` có sẵn cột dữ liệu gốc).
- `SimulatedProvider` cài `FetchOrders`: mỗi vài lượt sinh một đơn mới, thỉnh thoảng một đơn bị hãng hủy, một lượt lỗi mạng — để kiểm luồng nền khi chưa có hãng thật.

## 3. Luồng nền (hỏi định kỳ)

- Chạy khi đã đăng nhập và có ít nhất một dòng `AF_KETNOI` Bật + Tự động; dừng khi đăng xuất/tắt app. Mở màn AppFood **không** bắt buộc.
- Mỗi nền tảng một nhịp riêng theo chu kỳ của nó; gọi lần lượt (không song song hai lần hỏi cùng nền tảng).
- Mỗi lượt: `FetchOrders(mốc)` → với từng đơn: có rồi (trùng `NENTANG` + mã đơn hãng, ràng buộc P1) thì **cập nhật** theo §4, chưa có thì **thêm** trạng thái theo hãng (thường là Mới), nguồn "Hãng" → ghi mốc mới chỉ khi cả lượt ghi xong.
- Ghi file trong một giao dịch mỗi đơn; lỗi ghi một đơn không làm mất đơn khác, mốc không tiến (lượt sau lấy lại, chống trùng lo phần còn lại).
- Mở app sau khi tắt: lượt đầu hỏi từ mốc cũ, lấy bù đơn trong thời gian tắt mà hãng còn trả (đơn đã bị hãng tự hủy vẫn vào, trạng thái Hủy, để quán biết).
- Đơn mới vào: dùng nguyên cơ chế báo đơn mới, âm báo, cảnh báo quá hạn của P1 (giao diện P1 §3). Dòng đơn tự điền mặt hàng POS theo ánh xạ đã có (P1 §4).

## 4. Đồng bộ trạng thái

- **Quán → hãng:** bấm nút chuyển trạng thái (P1 §2) thì gọi hàm tương ứng của hãng **trước**, thành công mới ghi trạng thái mới. Lỗi chắc chắn: báo lỗi, giữ trạng thái cũ. Không rõ: ghi trạng thái mới kèm cờ "Chưa xác nhận với hãng"; lượt hỏi sau thấy trạng thái phía hãng thì xóa cờ hoặc báo lệch.
- Hãng không có thao tác tương ứng (ví dụ không có Sẵn sàng): chỉ đổi trong app.
- **Hãng → quán:** trạng thái hãng tiến hơn trong app (hãng hủy, tài xế đã lấy, hoàn tất) thì cập nhật theo, ghi nhật ký người thực hiện "Hãng". Hãng **hủy** đơn đã Đã nhận/Đang chuẩn bị: tô đỏ, âm báo, in phiếu hủy cho bếp (cùng cơ chế in chế biến, dòng số lượng âm) **[mặc định Claude]**.
- Không bao giờ lùi trạng thái theo hãng (luật tiến một chiều của P1 §2). Lệch ngược (app tiến hơn hãng) chỉ ghi nhật ký.

## 5. Tự nhận đơn

- Bật ở từng nền tảng. Đơn **Mới** đến từ hãng, sau thời gian chờ (mặc định 30 giây) mà chưa ai bấm Xác nhận/Từ chối: tự Xác nhận (gọi hãng như §4), in phiếu chế biến như khi bấm tay (P1 §5), nhật ký người thực hiện "Tự nhận".
- Không tự nhận khi đơn có dòng chưa ánh xạ (bếp không biết món nào) **[mặc định Claude]**: để Mới, cảnh báo như P1.
- Không tự nhận đơn nhập tay và đơn quá hạn hãng (hãng đã hủy).

## 6. Lỗi, mất mạng, hạn mức

- Hỏi lỗi mạng hoặc 5xx: lùi chu kỳ 2× mỗi lần lỗi liên tiếp, tối đa 5 phút; thành công thì về chu kỳ cấu hình.
- Lỗi xác thực (sai khóa, hết hạn): dừng hỏi nền tảng đó, trạng thái kết nối "Lỗi tài khoản", báo admin; chỉ chạy lại khi lưu cấu hình hoặc bấm Kiểm tra kết nối.
- Hãng báo quá hạn mức gọi (429): chờ theo thời gian hãng trả về, không ít hơn chu kỳ hiện tại.
- Mất kết nối quá 2 phút với nền tảng đang Tự động: thanh trạng thái màn AppFood và số trên menu AppFood chuyển cảnh báo (giao-dien §2) để quán mở app hãng ra xem tạm.

## 7. Nhật ký và bảo mật

- `AF_NHATKY` ghi: mỗi đơn thêm/cập nhật từ hãng, mỗi lần đẩy trạng thái, mỗi lần lỗi (gộp lỗi lặp: một dòng mỗi lần đổi loại lỗi, không ghi mỗi 20 giây).
- Không ghi Client Secret, token, header xác thực. Token giữ trong bộ nhớ, hết hạn thì xác thực lại một lần.
- Luồng nền chạy trong app đang mở CSDL. Nếu có hai app cùng hỏi một nền tảng, chống trùng theo mã đơn hãng (P1) giữ cho đơn không nhân đôi; đẩy trạng thái vẫn theo luật tiến một chiều.
