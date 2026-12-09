# Nghiệm thu, kế hoạch, rủi ro — AppFood polling

Quay lại [`index.md`](index.md). Chưa có hãng thật: kiểm bằng `SimulatedProvider` chạy polling (bật cờ dev).

## 1. Acceptance criteria

- [ ] AC1. File `_APPFOOD.FDB` cũ mở lên tự thêm cột mới; cấu hình cũ đọc ra Thủ công, đơn cũ giữ nguyên. `DATA.FDB` không đổi (đếm bản ghi).
- [ ] AC2. Tab Cấu hình: nhập tài khoản, Kiểm tra kết nối, lưu; Secret mã hóa DPAPI, để trống giữ cũ; Tự động mờ khi chưa hỗ trợ / chưa kiểm tra thành công; không admin không thấy tab.
- [ ] AC3. Giả lập Tự động: đơn mới tự vào lưới trong vòng một chu kỳ, trạng thái Mới, nguồn "Giả lập", có âm báo và số trên menu như P1.
- [ ] AC4. Hỏi lại nhiều lần cùng đơn: không nhân đôi (đếm `AF_DONHANG` theo mã đơn hãng = 1).
- [ ] AC5. Bấm Xác nhận/Từ chối/Sẵn sàng/Hoàn tất/Hủy: gọi hãng trước; giả lập trả lỗi chắc chắn → giữ trạng thái cũ, báo lỗi; trả Không rõ → đổi trạng thái kèm cờ, lượt sau xóa cờ.
- [ ] AC6. Giả lập hãng hủy đơn Đã nhận: app chuyển Hủy, dòng đỏ, âm báo, in phiếu hủy cho bếp; nhật ký người thực hiện "Hãng".
- [ ] AC7. Không bao giờ lùi trạng thái theo hãng (giả lập trả trạng thái cũ hơn → giữ, ghi nhật ký).
- [ ] AC8. Tự nhận đơn bật, 30 giây: đơn Mới đủ ánh xạ tự Xác nhận và in chế biến sau 30 giây; có dòng chưa ánh xạ thì không tự nhận; bấm tay trước 30 giây thì không tự nhận lần nữa.
- [ ] AC9. Giả lập lỗi mạng liên tiếp: chu kỳ lùi 2× tới tối đa 5 phút, chip chuyển vàng rồi đỏ sau 2 phút, chấm đỏ trên menu; có mạng lại về chu kỳ cũ, lấy bù đơn.
- [ ] AC10. Giả lập lỗi xác thực: dừng hỏi nền tảng đó, nhãn "Lỗi tài khoản", chạy lại khi lưu cấu hình.
- [ ] AC11. Tắt app 10 phút (giả lập vẫn "sinh" đơn theo giờ), mở lại: đơn trong lúc tắt vào đủ, không trùng.
- [ ] AC12. Nhật ký không có Secret/token; lỗi lặp không ghi mỗi chu kỳ.
- [ ] AC13. Không có đường nào tạo `TDONHANG`, đổi kho, ghi quỹ/công nợ từ đơn hãng (đếm bản ghi `DATA.FDB`).
- [ ] AC14. Luồng nền không làm đứng giao diện (thao tác bán hàng mượt khi giả lập trả chậm 30 giây).
- [ ] AC15. Build đạt, không cảnh báo mới; file `.cs` mới ≤ 500 dòng; `tools/check/Test-Rules.ps1` ĐẠT.

## 2. Kế hoạch implement

1. `Kazuko_FnB.Domain`: thêm trường cấu hình vào `AppFoodConnection` (hoặc tên đang dùng), `AppFoodFetchResult`, `AppFoodCallResult` (3 loại), cờ "Chưa xác nhận với hãng" trên đơn.
2. `Kazuko_FnB.Data`: nâng schema `_APPFOOD.FDB`; upsert đơn theo (nền tảng, mã đơn hãng) trong một giao dịch; đọc/ghi mốc đồng bộ và trạng thái kết nối.
3. `Kazuko_FnB.Services/AppFood`: mở rộng `IAppFoodProvider`; `AppFoodSyncRules` (hàm thuần: gộp trạng thái hãng vào đơn, không lùi, lùi chu kỳ); `AppFoodPoller` (luồng nền, `PollNow()`, sự kiện); `AppFoodAutoAccept`; nâng `SimulatedProvider`.
4. `Kazuko_FnB.UI`: tab Cấu hình (khung tài khoản), dải trạng thái kết nối, cột Nguồn, đếm lùi tự nhận, chấm đỏ menu; khởi động/dừng poller theo đăng nhập.
5. Brief `docs/briefs/appfood-polling.md`.

Giao `agy`: `-Spec docs/specs/appfood-polling/index.md`; dặn: không viết lớp hãng thật; HTTP qua lớp chung (TLS 1.2, timeout); không gọi mạng trên luồng UI.

## 3. Rủi ro

- **Chưa biết hãng nào có API tra đơn.** Tài liệu công khai cho thấy các hãng ưu tiên webhook; có hãng có thể chỉ cho webhook. Khi đó hãng đó không dùng được cách (a) và phải quay lại cách (b) relay hoặc P2a. Xác minh ngay khi có tài liệu từng hãng.
- Hãng thường tự hủy đơn nếu quán không xác nhận trong vài phút; độ trễ = chu kỳ hỏi + thời gian quán bấm. Chu kỳ 20 giây chấp nhận được; tự nhận đơn giảm rủi ro này.
- App tắt hoặc máy treo = không nhận đơn. Quán phải giữ app hãng/máy tính bảng dự phòng.
- Hãng có thể giới hạn số lần gọi; chu kỳ ngắn bị chặn. Giới hạn tối thiểu 10 giây, xử lý 429.
- Ký hợp đồng đối tác của từng quán (P1 Q1) có thể chỉ cấp webhook, không cấp tra đơn.

## 4. Câu hỏi mở

- **Q1.** Mặc định Tự nhận đơn tắt hay bật khi quán chuyển sang Tự động? Đề xuất: tắt, quán tự bật.
- **Q2.** Hãng hủy đơn đã nhận có in phiếu hủy cho bếp không? Đề xuất: có (bếp dừng làm).
- **Q3.** Hãng nối thật đầu tiên (P1 Q2) — cần trước khi viết spec lớp hãng.
