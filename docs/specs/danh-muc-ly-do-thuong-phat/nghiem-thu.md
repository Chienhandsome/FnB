# Nghiệm thu, kế hoạch, câu hỏi

## Acceptance criteria

- [ ] Ô Lý do có 4 nút Thêm / Sửa / Tải / Danh mục, kể cả khi danh sách trống; phiếu chỉ đọc thì không có.
- [ ] Thêm → lưu → lý do mới được chọn; lưu phiếu rồi mở lại vẫn đúng.
- [ ] Sửa: đổi tên, lưu; ô Lý do của phiếu đang mở hiện tên mới sau khi đóng hộp.
- [ ] Tên trống, tên trùng (khác hoa thường, khác dấu) bị chặn đúng câu ở `nghiep-vu.md`.
- [ ] Dòng mới: `STATUS = 30`, `ITEMTYPE = 0`, `SORTORDER` và `AUTOID` đúng, `PARENTID` trống; app gốc mở cùng DB thấy đủ.
- [ ] Xóa vào thùng rác, Khôi phục, Xóa vĩnh viễn: đúng như Tỉnh thành. Xóa vĩnh viễn lý do đang có phiếu dùng bị chặn.
- [ ] Phiếu giữ lý do đã vào thùng rác: mở và lưu không mất `DLYDOTHUONGPHATID`.
- [ ] Giá trị mặc định: đặt, xóa trống ghi đúng `STABLEDESC.DEFAULTID`; không tự điền phiếu mới.
- [ ] Hai dòng sẵn có ("Doanh số", "Tính sai cho khách") hiện đúng, không bị đổi khi chạy.
- [ ] Hộp không cuộn dọc ở 1366×768; đổi bảng màu thì đổi theo.
- [ ] Build 0 lỗi, `tools/check/Test-Rules.ps1` ĐẠT, không đổi schema, không động `DATA.FDB` gốc.

## Kế hoạch implement

1. `Domain`: `RewardPenaltyReasonModels.cs` (dòng lý do).
2. `Data`: `RewardPenaltyReasonRepository` (+ `.Recycle.cs`): đọc, lưu, thùng rác, khôi phục, xóa vĩnh viễn có kiểm tham chiếu, `LoadDefaultId/SaveDefaultId`; theo mẫu `ProvinceRepository`. `RewardPenaltyRepository.LoadActiveReasons` dùng lại hoặc gọi sang đây.
3. `Services`: `AuditText.RewardPenaltyReason.cs`; quyền qua `RewardPenaltyRules` nếu chọn Q2.
4. `UI`: `RewardPenaltyReasonCatalogView`, `RewardPenaltyReasonEditDialog`, `CatalogLinks.RewardPenaltyReasons` (+ khóa `CatalogKeys`), gắn vào `RewardPenaltyEditDialog.CatalogLink.cs`.
5. Cập nhật `anh-xa-combo.md`, `danh-muc-hop-thoai/index.md` (bỏ khỏi "Không làm").
6. Selftest repository (chỉ chạy khi Chiến đồng ý). Mỗi file `.cs` tối đa 500 dòng. Code giao `agy` theo `docs/workflow-agy.md`.

## Rủi ro

- Lý do vào thùng rác mà phiếu cũ còn giữ: ô Lý do phải giữ mục đó (xem `nghiep-vu.md` quy tắc 7), nếu không lưu phiếu làm mất lý do.
- Quyền và "Giá trị mặc định tự điền phiếu" chưa thử ở app gốc, đang suy theo Tỉnh thành và Kho hàng.

## Câu hỏi mở (kèm mặc định đề xuất)

- **Q1.** (Đã rõ: app gốc không có mục menu; chỉ mở từ ô Lý do.)
- **Q2.** (Chốt: theo đề xuất.) Quyền theo chức năng **Thưởng phạt** (ai Thêm/Sửa phiếu thì Thêm/Sửa lý do) hay không kiểm quyền như Tỉnh thành? *Đề xuất: theo Thưởng phạt.*
- **Q3.** (Chốt: theo đề xuất.) Cho chuyển vào thùng rác lý do đang được phiếu dùng (phiếu cũ vẫn hiện tên), hay chặn? *Đề xuất: cho phép, phiếu cũ vẫn hiện tên; chỉ xóa vĩnh viễn mới chặn.*
- **Q4.** (Xong 20/12: đã mở app gốc, kết quả ở `nghiep-vu.md`. Còn chưa thử: Giá trị mặc định có tự điền phiếu, Ảnh, quyền, Khôi phục.)
- **Q5.** (Chốt: theo đề xuất.) Có làm ô **Ảnh** trong hộp Thêm/Sửa (app gốc có)? *Đề xuất: bỏ, như Tỉnh thành (Q2 ở đó).*
