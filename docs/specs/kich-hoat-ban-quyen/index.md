# Spec: Kích hoạt bản quyền

- Trạng thái: **ĐÃ DUYỆT 11/12/2026** (C1–C3 theo đề xuất; C4 chưa có thông tin liên hệ).
- Base: `origin/main` @ `f8c2a50`
- Thay các quyết định B1 (chỉ làm giao diện) và B2 (hết hạn không chặn) của [ban-quyen-thong-tin.md](../ban-quyen-thong-tin.md).

## Bối cảnh
Hộp "Đăng ký bản quyền" đã có (desktop và cảm ứng), đã sinh được mã máy, nhưng "Cập nhật" chưa làm gì. Dùng thử 30 ngày, hết hạn chưa chặn.

## Mục tiêu
Bán bản quyền **vĩnh viễn**, kích hoạt **offline**, không tốn chi phí. Người dùng không tự tạo được mã đăng ký dù đã decompile app.

## Phạm vi
- Làm: ký và kiểm mã (ECDSA P-256), lưu mã, chặn khi hết dùng thử, tool cấp mã riêng, cập nhật hai hộp và thanh trạng thái (desktop, cảm ứng).
- KHÔNG làm: thanh toán trong app, máy chủ bản quyền, thu hồi mã, bản quyền theo năm, bản quyền điện thoại/KDS/TV, đổi schema, obfuscate ([brief](../../briefs/chong-dich-nguoc.md)).

## Các phần
- [nghiep-vu.md](nghiep-vu.md): mã đăng ký, dùng thử, chặn gì, cấp mã.
- [giao-dien.md](giao-dien.md): hộp thoại, câu báo, tool cấp mã.
- [nghiem-thu.md](nghiem-thu.md): tiêu chí, kế hoạch, rủi ro, câu hỏi mở.
