# Brief: AppFood P2 nhận đơn bằng polling

Spec: [`docs/specs/appfood-polling/`](../specs/appfood-polling/index.md) (Chiến duyệt 09/12). Issue #101.

## Đã làm (09/12, agy 1 vòng, commit `723ae17`, base `09fa009`)
- `_APPFOOD.FDB` lên schema 2: cột tài khoản/chu kỳ/tự nhận/mốc/trạng thái kết nối trên `AF_KETNOI`; `CHUAXACNHAN`, `TRANGTHAIGOC`, `GIOHANGHUY` trên `AF_DONHANG`. `DATA.FDB` không đổi.
- Luồng nền `AppFoodPoller` (bật sau đăng nhập nếu file AppFood đã có, hoặc khi admin lưu Tự động), luật thuần `AppFoodSyncRules`: gộp trạng thái không lùi, hãng hủy đơn đã nhận → in phiếu hủy bếp (số lượng âm), lùi chu kỳ 2× tới 5 phút, lỗi xác thực dừng hỏi, tự nhận đơn đủ ánh xạ.
- Đổi trạng thái gọi hãng trước (lỗi → giữ cũ; Không rõ → cờ "chưa XN", lượt sau xóa cờ); chạy ngoài luồng UI.
- Tab Cấu hình viết lại (bảng 4 nền tảng + khung tài khoản, Kiểm tra kết nối, Secret DPAPI). Tab Đơn hàng: chip kết nối, cột Nguồn, đếm lùi tự nhận, Xem dữ liệu gốc (admin). Chấm đỏ menu khi mất kết nối > 2 phút.
- Chưa có lớp nối hãng thật: giả lập bật bằng `--appfood-gia-lap`, điều khiển bằng từ khóa trong Merchant ID (HUY, LUI, LOIMANG, LOITK, CHAM, LOIDAY, KHONGRO, 429, SAITK).
- Claude sửa: thêm `using` thiếu; đổi 2 file về CRLF để kiểm phạm vi khỏi báo sai.

## Chưa kiểm
- Không chạy selftest (Chiến chốt chỉ build). AC1–AC14 chưa kiểm tay; AC13 chỉ kiểm bằng đọc code.

## Còn lại
- Chiến chạy `--appfood-gia-lap` trên bản sao DB, kiểm AC1–AC14.
- Khi có API thật: nhiều máy cùng chạy poller sẽ cùng hỏi hãng; cân nhắc chỉ một máy hỏi.
