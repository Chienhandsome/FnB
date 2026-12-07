# Brief: bỏ Thùng rác ở Danh mục nhân viên (07/12/2026)

Base `b55bc85`. Chiến chốt: "bỏ luôn Thùng rác", dữ liệu cũ là data test.

## Đã làm
- Delete, Shift+Delete, nút Xóa, menu Xóa: xóa hẳn. Nhân viên đang dùng bị chặn; thư mục phải rỗng.
- Gỡ `EmployeeTrashDialog`, `SoftDelete`, `Restore`, `LoadTrash`, nút Thùng rác, mục "Xóa vĩnh viễn".
- Spec `nhan-su-cay.md` viết lại (cố ý khác app gốc); ghi chú ở `chien-chot-28-11.md`.
- Sửa ca selftest `EmployeeTree*`, `Employee.Ui` theo hành vi mới.
- Build lại 0 lỗi, 3 cảnh báo (MSB3277, MSB3270); `Test-Rules.ps1` ĐẠT.

## Còn lại
- Dòng `DNHANVIEN` `STATUS = 0` cũ không bị xóa khỏi CSDL, chỉ ẩn. Chưa đụng CSDL nào.
- `docs/specs/kazuko-tea-clone.md:69` còn ghi `-30` là xóa mềm.

## Chưa kiểm
- Chưa chạy selftest (ca đã sửa mới chỉ biên dịch). Chưa bấm thử trong app.

## Bấm thử
1. Delete một nhân viên không dùng ở đâu: hỏi xác nhận, mất hẳn.
2. Delete nhân viên có phiếu thu chi: bị chặn, nêu số phiếu.
3. Delete thư mục còn người: bị chặn; thư mục rỗng: xóa được.
4. Shift+Delete làm giống Delete; không còn nút Thùng rác.

