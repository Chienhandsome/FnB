# Trả món báo bếp

- 25/12/2026: kiểm lỗi và viết spec [`../specs/tra-mon-bao-bep.md`](../specs/tra-mon-bao-bep.md). Chưa code.
- Đúng là lỗi, gồm hai phần: (1) tắt tự in thì trả món rồi thanh toán không báo bếp; (2) màn hình bếp không trừ món trả dù đã gửi lại, vì dòng trả mang ghi chú "Trả đồ".
- Cách kiểm: build `ac4ee8a` ra thư mục tạm, chương trình nhỏ chạy `TouchOrderForm` trên bản chép `TEMPLATE.FDB`, máy in giả, 8 ca. Không chạy selftest, không sửa code trong repo.
- Chiến duyệt cả 5 điểm ở §3 của spec (25/12/2026). Đợt 3 đã lên `main` (`f69a7af`), đã rà spec lại trên base này (thêm N11). Bước kế: đưa spec lên `main` (Chiến cho phép 25/12), giao agy viết, Claude kiểm.
- Chưa kiểm: máy in thật và trang màn hình bếp trên trình duyệt (đọc thẳng dữ liệu của màn hình); luồng máy bàn và điện thoại (mới đọc mã); combo, ly có topping, đơn tại quầy.
