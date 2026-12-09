# Brief: 3 spec theo đối chiếu KZPOS (09/12/2026)

Nguồn: `D:\DownLoad\doi-chieu-kzpos-flow-09-12.md`. Chiến chốt 09/12: (1) HĐĐT tự động làm luôn, (2) AppFood nhận đơn bằng polling (cách a), (3) làm KDS trước màn hình phụ. Chỉ viết spec, chưa code; giao agy khi hồi quota.

## Đã làm (base `ce76652`, chưa commit)
- `docs/specs/hddt-tu-dong/` — chế độ Thủ công/Tự động theo cửa hàng, mốc bật, bảng `HDDT_TUDONG`, luồng nền gọi lại `Issue`/`SendPending`/`CheckAgain` có sẵn, lịch thử lại, "Cần xuất tay". Ghi sửa đổi 4 vào `hoa-don-dien-tu/index.md`.
- `docs/specs/appfood-polling/` — cấu hình tài khoản hãng, mở rộng `IAppFoodProvider` (`FetchOrders` theo mốc), poller nền, đồng bộ trạng thái hai chiều, tự nhận đơn (mặc định tắt), lùi chu kỳ khi lỗi. Lớp hãng thật là spec riêng.
- `docs/specs/kds/` — trạm chọn In giấy/Màn hình/Cả hai, bảng `TR_KDS_MON` trong `DATA_TRAM.FDB`, 3 nguồn (F10, Gửi bếp từ điện thoại, AppFood Đã nhận), 4 bước như KZPOS, hủy món đỏ nhấp nháy, trang web LAN dùng chung `RemoteOrderServer`. Đề xuất chia 2 đợt agy.

## Đã duyệt
- 09/12/2026 Chiến "Duyệt cả 3": mọi mục [mặc định Claude] và câu hỏi mở theo đề xuất (KDS chạy trang web LAN, không ghi trạng thái món vào bill; chặn HĐĐT Tự động với MobiFone). Còn mở: hãng AppFood nối thật đầu tiên.

## Việc tiếp
- Giao agy khi hồi quota: `hddt-tu-dong`, `appfood-polling`, `kds` (2 đợt `kds-d1`, `kds-d2`).

## Chưa kiểm
- Hãng nào có API tra đơn (rủi ro chính của polling) — chưa có tài liệu.
- Chưa đối chiếu với KZPOS thật cho phần chưa xác minh trong bản đối chiếu.
