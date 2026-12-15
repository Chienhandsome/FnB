# Thùng rác danh mục

Spec: `docs/specs/thung-rac-danh-muc.md` (đã duyệt 15/12, bằng chứng app gốc §6).

## Đã làm (15/12, Claude)
- Nền chung: `Data/RecycleBin.cs` (STATUS 30 ↔ -30, ghi USERMODIFIEDID/TIMEMODIFIED), `Domain/RecycleText.cs` (chữ hỏi đúng gốc), `UI/CatalogView.Trash.cs` (nút "Thùng rác" cuối cây, `SupportsTreeTrash`, Shift+Delete, menu Khôi phục / Xóa vĩnh viễn).
- Mẫu Khách hàng: `CustomerRepository.Recycle.cs` (đưa vào thùng rác, khôi phục chặn trùng tên/mã), `CatalogView.Customer.Trash.cs`; kiểm trùng bỏ qua bản STATUS -30.
- Xóa vĩnh viễn: tạm chỉ quản trị; vẫn kiểm tham chiếu như cũ.
- Chiến thử tay đạt 15/12.

- Nhóm 1 (agy 1 vòng, commit 87dfb9d): Mặt hàng, Phòng/bàn theo mẫu Khách hàng; kiểm trùng mã/mã vạch/tên bỏ qua bản -30 (DB không có unique index ngoài ID). Build đạt, chưa thử tay.
- ĐVT (Claude, patch `danh-muc-don-vi-tinh.patch`, chưa commit): hộp `RecycleBinDialog` dùng chung cho danh mục mở từ combo.

- Nhóm 2 (agy 1 vòng + fix(claude), commit 2403010): Nhân viên (đảo `bo-thung-rac-nhan-vien.md`), NCC, Kho, Cửa hàng, Ca, Lý do thu chi, TK ngân hàng; nút cuối cây (Chiến chốt 15/12). Cây Nhân viên chỉ "Tất cả" + "Thùng rác" vì pane thư mục đang ẩn. Chặn đưa kho/cửa hàng cuối cùng và lý do hệ thống vào thùng rác; kho/cửa hàng mặc định bị đưa vào thì bỏ mặc định. Nút Xóa trong hộp sửa MH/bàn đưa vào thùng rác. Build đạt, chưa thử tay.

- Nhóm 3 (agy 1 vòng, commit 9bf94d9): Mục đích đặt, Loại phòng, Tỉnh thành dùng `RecycleBinDialog` (nút "Thùng rác" trên thanh nút, Shift+Del xóa vĩnh viễn chỉ quản trị); tỉnh mặc định đưa vào thùng rác thì bỏ mặc định. Build đạt, chưa thử tay.
- Nhóm 4 (agy 1 vòng + fix(claude), commit 61fc735): Khuyến mại, Voucher, Thẻ trả trước, Mật khẩu wifi (nút cuối cây), Ghi chú pha chế (nút Thùng rác trên hộp; xóa nhánh đưa cả con vào). Thẻ/voucher giữ số dư, mệnh giá. Claude thêm chặn khôi phục đợt KM giao ngày với đợt cùng loại. Bán hàng/thanh toán đã lọc STATUS = 30 (agy rà). Màn cảm ứng ghi chú pha chế vẫn xóa hẳn. Build đạt, chưa thử tay.
- Nhóm 5 (agy 1 vòng, commit 025d62f): menu chọn món có "Chuyển thùng rác" + "Xóa khỏi hệ thống" (chỉ quản trị); Phương thức đặt có nút Thùng rác trên cây, chặn khi còn con, khôi phục chặn trùng tên, cha mất thì về gốc; lý do thu chi trên cây Phiếu thu chi: Delete vào thùng rác, Shift+Delete xóa hẳn (quản trị); thêm nhanh mặt hàng bỏ qua bản -30; lưu vết ghi "Chuyển ... vào thùng rác". Build đạt, chưa thử tay.
- Nhóm 6 (agy 1 vòng dừng giữa chừng vì hết hạn mức + fix(claude), commit af8948b; spec `thung-rac-nhom.md`): 7 bảng nhóm (nhóm MH, khu vực, nhóm khách, NCC, voucher, thẻ, wifi) và cây nhóm menu chọn món SDDV có mục "Thùng rác" trên menu cây; Xóa/Delete chuyển vào thùng rác, vẫn chặn khi còn mục/nhóm con đang dùng; Shift+Delete xóa vĩnh viễn chỉ quản trị; khôi phục chặn trùng tên, cha mất thì về gốc; Save bỏ qua cha -30; nút Xóa hộp sửa khu vực chuyển vào thùng rác. Claude sửa 2 lỗi biên dịch selftest. Build đạt, chưa thử tay. Code thùng rác danh mục xong.

## Còn lại
- Chiến test tay (nhóm 1–6). Tài liệu spec §4 đã sửa 15/12 (nhan-su-cay, chien-chot-28-11 mục 3, khac-app-goc).
- Thư mục nhân viên giữ ẩn như cũ (Chiến 15/12). Không có luật "xóa thư mục kèm con".
- Ô tham chiếu trong hộp Cấu hình (`ConfigRepository`, trừ nhân viên) còn đọc cả bản -30: chưa sửa, có từ trước.

## Chưa kiểm
- Quyền xóa vĩnh viễn của user không phải admin ở app gốc.
- Selftest 15/12 (Chiến duyệt, main af8948b, bản chép POS TAP/Database/DATA.fdb): 2279 đạt, 50 lỗi. 17 lỗi thùng rác đều do ca test (nhóm 6 tìm dòng mô tả hộp Thùng rác trong Label, nhóm 4 bấm "Xóa" khi mục còn mờ vì menu chưa mở); Claude đã sửa 2 ca, chưa commit, chưa chạy lại. 33 lỗi khác (in/xuất Excel, số phiếu, giao diện) chưa rõ nguyên nhân; lần chạy trước (2009 đạt, 0 lỗi) có từ trước thùng rác nhóm 1; Claude điều tra 15/12: khoảng 22 ca in lỗi vì ca test chưa theo quyết định "số in dấu chấm" (493083a, 12/12), đã sửa hàm đọc số dùng chung `TryParseReportNumber` và ca in bill SDDV (chưa chạy lại selftest); 2 ca số phiếu lỗi vì `POS TAP/Database/DATA.fdb` bị ghi phiếu DH26/00001-00002 và bill sáng 15/12 (Administrator), chờ Chiến xem; 10 ca còn lại không phải lỗi app: 7 ca kỳ vọng cũ trước style V8 (ST1-3 màu theo việc V8-1, ST1-4 viền tab `Border`, Báo giá đầu cột màu chính và nhãn bỏ "*", Xuất lại bỏ qua dải mô tả, Thống kê doanh thu TỔNG THỰC THU màu chính, Nhân sự cây #7 pane thư mục ẩn + ô bắt buộc nền vàng), đã sửa ca test; B5-7 trừ tổng chưa thanh toán có sẵn trong DB (đo trước khi gieo dữ liệu thử); Tồn theo ngày tìm cột Excel theo tiêu đề (cột "Tồn 2 ĐVT" tự ẩn từ 12/12); ST1-3 thêm ngoại lệ nút Làm mới trên cây nhóm (t.Info, V8-3); hàm đọc số in hiểu "58,3"/"58,3%". Selftest 15/12 chiều: 2327 đạt, 2 lỗi (số phiếu DH26, do DB gốc có sẵn phiếu Chiến tạo).
