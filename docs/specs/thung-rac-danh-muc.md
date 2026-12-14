# Spec: Thùng rác ở mọi danh mục

- Trạng thái: **CHỜ CHIẾN DUYỆT**. Chiến chốt 14/12/2026: có lại thùng rác **ở mọi danh mục**, luật và quyền xóa vĩnh viễn **như app gốc**. Base `b227e5a`.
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

## 3. Luật chung (khi gốc không nói khác)
- **Xóa** (Delete, nút Xóa, menu Xóa, nút Xóa ở thanh cây `fb1412-sua-nho.md` S6): hỏi xác nhận → `STATUS = -30`, cập nhật `USERMODIFIEDID/TIMEMODIFIED`. **Không** chặn vì đang được dùng (dữ liệu cũ vẫn trỏ tới được).
- Bản ghi `-30` **không** hiện ở danh mục, combo chọn, tìm kiếm, bán hàng, order từ xa; báo cáo/bill cũ vẫn hiện tên (đọc theo ID không lọc STATUS).
- Thư mục (cây): xóa thư mục = đưa cả thư mục và con vào thùng rác.
- **Nút "Thùng rác"** trên thanh công cụ của mỗi danh mục: mở hộp liệt kê bản ghi `-30` (tên, người xóa, lúc xóa), chọn nhiều được; nút **Khôi phục** (về `30`, kiểm trùng tên với bản đang hoạt động, trùng thì báo không khôi phục dòng đó) và **Xóa vĩnh viễn** (chặn khi còn tham chiếu, nêu nơi dùng như luật xóa cứng hiện có của từng danh mục).
- Quyền xóa vĩnh viễn: như gốc (§6); chưa xác minh được thì chỉ admin.
- Hộp thùng rác là **một hộp chung** (tham số: bảng, cột tên, hàm kiểm tham chiếu), không viết riêng từng danh mục.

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

## 6. Bằng chứng app gốc
| Danh mục | Có thùng rác | Xóa vĩnh viễn: quyền | Ghi chú |
|---|---|---|---|
| (người làm điền) | | | |
