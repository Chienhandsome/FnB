# Brief: Kivaro Trà Sữa

Spec [kivaro-tra-sua](../specs/kivaro-tra-sua/index.md), **ĐÃ DUYỆT 25/12**. Base `5026aa2`, 25/12/2026. Chưa code.

## Đã làm
- Đọc mã bán hàng, combo, kho, giá vốn, in bếp, bộ cài; viết spec 5 tệp.
- Chiến chốt: bộ cài riêng chung mã nguồn, topping gộp giá ly, mỗi size một mặt hàng, key `KIVARO-TRASUA`, desktop và cảm ứng cùng lúc.
- Chép ảnh nền đăng nhập Chiến gửi vào `docs/specs/kivaro-tra-sua/img/`.

## Còn
- Q4: ai thêm mã key trên máy chủ. Ảnh nền bản sạch trước khi phát hành.
- Đợt 1: kế hoạch ở [`plans/kivaro-tra-sua-dot-1.md`](../plans/kivaro-tra-sua-dot-1.md). Chờ đợt 3 của máy chủ, máy con lên `main` vì trùng tệp.

## Lệnh làm qua đêm (Chiến, 25/12, trước khi đi ngủ)
- "làm cho xong 4 đợt cho đến sáng rồi test, selftest sau"; vướng thì xem bên khác làm sao rồi tự quyết định.
- Bắt đầu khi phiên máy chủ, máy con xong hết việc. Không chạy selftest (`-SkipSelfTest`), mọi quyết định tự chốt ghi vào spec kèm chữ `TẠM`.
- Không đổi: không sửa `POS TAP/`, không đổi cấu trúc `DATA.FDB`, không force-push.

## Chưa kiểm
- Spec dựa trên đọc mã, chưa chạy app. Khuyến mại với ly có topping chưa đọc hết mã. Cách chọn bản lúc build đã thử trên bản chép tạm (đạt), chưa thử F5.
