# Brief: danh mục Lý do thưởng phạt

- 20/12: spec `docs/specs/danh-muc-ly-do-thuong-phat/` đã duyệt (Q2, Q3, Q5 theo đề xuất). Đã đối chiếu app gốc trên bản chép (menu, ô Lý do, hộp danh mục, báo trùng, hỏi xóa); CSDL gốc không đổi (mã băm trước/sau).
- Thêm: `RewardPenaltyReasonRow`, `RewardPenaltyReasonRepository` (lưu, thùng rác, khôi phục, xóa vĩnh viễn có kiểm `TTHUONGPHAT`, giá trị mặc định), `AuditText.RewardPenaltyReason`, `RewardPenaltyReasonCatalogView`, `RewardPenaltyReasonEditDialog`, `CatalogLinks.RewardPenaltyReasons` (+ `CatalogKeys.RewardPenaltyReason`, `EditRewardPenaltyReason`), đăng ký `catalog:DLYDOTHUONGPHAT` ở `ScreenFactory.HostedDialogs`.
- `RewardPenaltyEditDialog`: ô Lý do có 4 nút; nạp qua `RewardPenaltyService.LoadReasonLookup(keepId)` và nạp lại khi gán phiếu, nên phiếu giữ lý do đã vào thùng rác không mất lý do.
- Quyền theo chức năng Thưởng phạt (View/Add/Edit/Remove). Không ô Ảnh, không thư mục.
- Build 0 lỗi (ra thư mục tạm), Test-Rules ĐẠT. Làm tay theo mẫu Tỉnh thành, không qua agy, không chạy selftest, chưa commit.
- Chưa kiểm: chưa bấm thử trong app (Thêm/Sửa/Tải/Danh mục từ ô Lý do, thùng rác, khôi phục, xóa vĩnh viễn, giá trị mặc định, phiếu giữ lý do đã vào thùng rác); chưa viết selftest. Chưa thử ở app gốc: Giá trị mặc định có tự điền phiếu, Ảnh, quyền, Khôi phục.
