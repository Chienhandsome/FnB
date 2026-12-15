# Spec: Thùng rác ở mọi danh mục

- Trạng thái: **ĐÃ DUYỆT** (Chiến 15/12 "làm thùng rác đi", giao agy theo nhóm; §3 sửa theo app gốc đã xem 15/12). Chiến chốt 14/12/2026: có lại thùng rác **ở mọi danh mục**, luật và quyền xóa vĩnh viễn **như app gốc**. Base `b227e5a`.
- Loại: **nặng** (đụng xóa ở mọi danh mục, đảo chốt 07/12 nhân viên và 21/11 menu chọn món). Chia nhiều patch theo nhóm danh mục.

## 1. Quy ước engine gốc (`docs/reference/no1lib-engine.md` §47, §54)
- `STATUS = 30` hoạt động, `STATUS = -30` trong thùng rác (xóa mềm, `MoveToRecycle`); `Delete()` = `DELETE FROM` (xóa vĩnh viễn).
- Bản chép DEMO.FDB 14/12: **không bảng D\* nào có dòng `STATUS = -30`** → chưa có mẫu dữ liệu, phải tạo trên bản chép khi kiểm.

## 2. Việc đầu tiên: đối chiếu app gốc
Mở app gốc (báo Chiến trước), với **từng danh mục** dưới đây ghi vào §6: có Thùng rác không; Delete/Shift+Delete làm gì; trong thùng rác có Khôi phục, Xóa vĩnh viễn, Làm rỗng không; quyền nào được xóa vĩnh viễn (tài khoản không phải admin); chặn xóa vĩnh viễn khi đang dùng ra sao.
- Mặt hàng (kể cả menu chuột phải "Chuyển thùng rác" + "Xóa khỏi hệ thống" ở màn chọn món), nhóm mặt hàng
- Khách hàng, nhóm khách; Nhà cung cấp, nhóm NCC
- Nhân viên (cây), ca làm việc
- Bàn, khu vực; bảng giá
- Kho hàng; cửa hàng; tỉnh thành; lý do thu chi
- Khuyến mại, voucher, thẻ trả trước
- Đơn vị tính (`danh-muc-don-vi-tinh.md`)
Danh mục nào gốc **không** có thùng rác: vẫn làm (Chiến chốt "mọi danh mục"), theo luật chung §3, ghi vào `docs/khac-app-goc.md`.

## 3. Luật chung (theo app gốc, đã xem 15/12 §6)
- **Xóa** (Delete, nút "Xóa (Del)", menu Xóa, nút Xóa ở thanh cây): hỏi "Bạn có muốn chuyển (N) dữ liệu đang chọn tới thùng rác không?" + dòng "Lưu ý: Dữ liệu chưa bị xóa ra khỏi hệ thống, để xóa hẳn ra khỏi hệ thống bạn bấm Shift + Delete" → `STATUS = -30`, cập nhật `USERMODIFIEDID/TIMEMODIFIED`. **Không** chặn vì đang được dùng.
- **Shift+Delete** ở danh sách thường: hỏi "Bạn có muốn xóa (N) dữ liệu đang chọn vĩnh viễn khỏi hệ thống không?" → xóa vĩnh viễn (luật bên dưới).
- **Xóa vĩnh viễn** (Shift+Delete, hoặc Xóa khi đang ở thùng rác, hoặc "Xóa vĩnh viễn"): còn tham chiếu thì báo "Không thể xóa <Tên danh mục> '<tên>' vì còn <n> liên kết tới <Tên danh mục> này." (chọn nhiều thì hỏi "Bạn có muốn tiếp tục không?" để bỏ qua dòng đó, làm dòng sau). Đếm tham chiếu dùng luật kiểm hiện có của từng danh mục.
- Bản ghi `-30` **không** hiện ở danh mục, combo chọn, tìm kiếm, bán hàng, order từ xa; báo cáo/bill cũ vẫn hiện tên (đọc theo ID không lọc STATUS).
- Thư mục (cây): xóa thư mục = đưa cả thư mục và con vào thùng rác.
- **Chỗ xem thùng rác:**
  - Danh mục **có cây nhóm** (mặt hàng, khách hàng, NCC, nhân viên…): nút **"Thùng rác"** (icon thùng rác) cuối cây nhóm. Chọn nút này thì lưới hiện bản ghi `-30`, "Thêm mới" mờ, nút "Xóa (Del)" = xóa vĩnh viễn, menu chuột phải có **Khôi phục** (hỏi "Bạn có muốn khôi phục (N) dữ liệu được chọn không?") và **Xóa vĩnh viễn**.
  - Danh mục **không có cây** (hộp danh mục nhỏ: kho hàng, ĐVT, tỉnh thành…): nút **"Thùng rác"** trên thanh công cụ mở hộp "Thùng rác", tiêu đề "Dữ liệu <Tên danh mục> bị xóa hoặc không dùng tới.", thanh nút Khôi phục / Xem chi tiết / Xóa vĩnh viễn / Thuộc tính (thông tin chi tiết và các tham chiếu), nút Thoát. Hộp này là **một hộp chung** (tham số: bảng, cột tên, hàm kiểm tham chiếu).
- Khôi phục: về `30`, đúng thư mục cũ; trùng tên với bản đang hoạt động thì báo, không khôi phục dòng đó.
- Quyền xóa vĩnh viễn: chưa xem được với tài khoản không phải admin → **chỉ admin** (ghi `docs/khac-app-goc.md` nếu sau này thấy khác).

## 4. Chỗ phải đảo lại
- Nhân viên: `docs/briefs/bo-thung-rac-nhan-vien.md` đã gỡ `EmployeeTrashDialog`, `SoftDelete`, `Restore`, `LoadTrash` → xem lịch sử git trước `b55bc85` để lấy lại ý, nhưng dùng hộp chung §3.
- Menu chọn món (21/11, một mục "Xóa" xóa hẳn): trả về 2 mục như gốc hoặc theo §6.
- Mọi chỗ "xóa cứng" hiện có ở danh mục: thành xóa vĩnh viễn trong thùng rác; luật kiểm tham chiếu giữ nguyên, dời sang bước xóa vĩnh viễn.
- Sửa `nhan-su-cay.md`, `chien-chot-28-11.md` mục 3, `docs/khac-app-goc.md` dòng "Menu chọn món", memory đã ghi.

## 5. Nghiệm thu
- [ ] Mỗi danh mục: xóa → mất khỏi lưới và combo; mở Thùng rác thấy; Khôi phục → về lại đúng chỗ (thư mục cũ).
- [ ] Xóa mặt hàng đã bán: xóa vào thùng rác được; báo cáo cũ vẫn hiện tên; xóa vĩnh viễn bị chặn, nêu số bill.
- [ ] Khôi phục khi đã có bản trùng tên: báo, không khôi phục.
- [ ] Người không có quyền: không thấy/không bấm được Xóa vĩnh viễn (theo §6).

## 6. Bằng chứng app gốc (Claude tự mở bản chép `D:\fnb-claude\postap`, chạy quyền thường, tài khoản Admin, 15/12/2026)
| Danh mục | Có thùng rác | Thấy gì |
|---|---|---|
| Khách hàng (có cây) | Có, nút "Thùng rác" cuối cây nhóm | Xóa → hỏi chuyển thùng rác (kèm lưu ý Shift+Delete); ở Thùng rác: Thêm mới mờ, Xóa = "xóa vĩnh viễn khỏi hệ thống", chuột phải Khôi phục / Xóa vĩnh viễn; Khôi phục hỏi rồi trả về Tất cả |
| Mặt hàng (có cây) | Có, nút "Thùng rác" cuối cây | Shift+Delete hỏi xóa vĩnh viễn ngay; món còn dùng: "Không thể xóa Mặt hàng 'NHAP MOI 1' vì còn 7 liên kết tới Mặt hàng này. Bạn có muốn tiếp tục không?" |
| Kho hàng (hộp nhỏ, không cây) | Có, nút "Thùng rác" trên thanh hộp | Mở hộp "Thùng rác": Khôi phục, Xem chi tiết, Xóa vĩnh viễn, Thuộc tính, Thoát |
| Lý do thu chi (menu QUỸ, hộp nhỏ) | Có, nút "Thùng rác" trên thanh hộp | Cùng hộp danh mục chung như Kho hàng; hộp "Thùng rác" giống hệt (tiêu đề gốc ghi nhầm "Nhân viên") |
| Đơn vị tính (không có menu, mở từ ô ĐVT trong hộp mặt hàng → "Danh mục") | Có, nút "Thùng rác" trên thanh hộp | Ô ĐVT có thanh Thêm / Tải / Danh mục; "Danh mục" mở hộp "Đơn vị tính": Thêm mới ▾, Xóa, Chỉnh sửa, Làm mới, Thùng rác, ô "Giá trị mặc định", danh sách có icon |
| Các danh mục khác | Chưa mở từng cái | Cùng engine No1Lib (form danh mục chung) nên coi như giống 2 kiểu trên |
| Quyền xóa vĩnh viễn (không phải admin) | Chưa xem | Tạm chỉ admin |
