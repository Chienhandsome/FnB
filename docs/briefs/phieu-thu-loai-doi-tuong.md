# Phiếu thu/chi – hàng "Loại đối tượng" (T1, 12/12/2026)

Base: b28bb09. Chưa commit.

## Lỗi
Layout gốc (SFORM, form 527 px) đặt nhãn "Loại đối tượng" phía trên ô (401,98) và ô cboLOAIDOITUONG (401,117, rộng 117) cạnh "Tên đối tượng", thò ra mép phải 518 trong khi các ô khác dừng ở 396. DynamicForm giữ nguyên nên hàng đó có nhãn trên, ô lệch.

## Đã làm
- Dialogs/PhieuThuDialog.ObjectTypeRow.cs (mới): `MoveObjectTypeToOwnRow(layout)` chạy trước `new DynamicForm` – đặt ô về cột của txtTENDOITUONG, tâm hàng giữa hàng trên và "Tên đối tượng", nhãn cùng hàng bên trái; thu `layout.Width` bớt đúng phần ô cũ thò ra (527 → 405) để DynamicForm giãn các ô kín hộp. Chỉ đếm ô nhập (bỏ Container phủ cả form).
- Không đổi nghiệp vụ, tên control, thứ tự Tab theo hàng (Loại đối tượng giờ trước Tên đối tượng).
- Ghi chú nhóm 1: C2 đánh dấu đã sửa (b28bb09).

## Đã kiểm
Build rc=0, Test-Rules ĐẠT; chụp trên màn hình phiếu thu và phiếu chi.

## Chưa kiểm
- Selftest chưa chạy (không có assert vị trí ô này).
- Các chế độ tạm ứng lương, chi lương, thẻ trả trước dùng chung layout: chưa chụp.
- Thứ tự Tab thực tế khi nhập tay.
