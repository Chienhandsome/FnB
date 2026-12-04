# Brief: ghi chú pha chế, nút thiếu, import định lượng, cập nhật nhanh (04/12/2026)

- Spec `specs/dem-0412-de.md` (2 spec con). Code `e552242`, agy 2 vòng; báo cáo issue #85, điểm TẠM issue #86.
- Đã kiểm: đọc hết diff, build. Chưa kiểm: selftest (dồn cuối đợt), bấm tay.
- Ghi chú pha chế: quản lý cây trong hộp "Đặt ghi chú" (quản trị, nháy phải).
- Hộp Mặt hàng, Khu vực, Bàn: bỏ "In (Ctrl+P)"; tab Định lượng xuất excel.
- Menu tab dưới: "Tìm kiếm..." mờ, "Thuộc tính" cho 13 bảng (`RecordAuditRepository`).
- Lưới mặt hàng: "Import định lượng", "Cập nhật nhanh (excel)"; công thức giá dùng chung ở `ProductRepository`.
- TẠM chính: giá trong tệp khác giá tự tính từ định lượng thì lỗi dòng; import định lượng luôn tính lại cả hai giá.
- Claude tự sửa 2 lỗi biên dịch (hàm kiểm quyền, `Font` mơ hồ).
- 04/12 selftest cuối: hộp Cập nhật nhanh không mở được (lỗi thật), ca E1–E3 bấm trên hộp chưa mở. Sửa `b44e0d9`; thử bằng script luồng E1 và F4 đúng giá; E2, E3, F1–F3, F5, F6 chưa chạy.
- 04/12 selftest chạy lại trên `bcb1b50`: các ca E, F đạt hết.
