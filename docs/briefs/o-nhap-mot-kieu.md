# Ô nhập một kiểu (T5/C2, 12/12/2026)

Base: 493083a. Chưa commit. Quyết định: docs/work/soat-ui-muc-c.md §4.

## Trước
Ba kiểu: ô tự vẽ (InputBox ô tìm, FieldFrame, DateBox) viền 1,8px, focus 2,4px; ô thường (TextBox/NumericUpDown/ComboBox qua ThemedBorder.AttachRounded) viền 1px không đổi màu khi focus; ComboBox phẳng có nút xám vuông + tam giác đen; ImageCombo góc vuông, mũi tên "▾".

## Đã làm
- Controls/FieldArrow.cs (mới): chữ V mảnh màu TextMuted; `PaintComboButton` vẽ đè vùng nút combo (GetComboBoxInfo) sau WM_PAINT; `Attach(combo)` cho combo không qua ThemedBorder.
- ThemedBorder.NcPainter (bo góc): Enter/Leave/EnabledChanged vẽ lại viền; viền màu Primary khi ContainsFocus; combo vẽ nút trước rồi vẽ viền.
- InputBox, FieldFrame: nét 1*s, inset 0.5*s; focus chỉ đổi màu. FieldFrame bọc combo thì gắn FieldArrow.
- ImageCombo: bo góc 8, nền ngoài góc theo Parent, mũi tên FieldArrow.

## Đã kiểm
Build rc=0, Test-Rules ĐẠT. Chụp trên màn hình (KAZUKO_RENDER_ONSCREEN=1, ảnh ẩn không vẽ viền non-client): Mặt hàng, Phiếu nhập kho, Lưu vết hoạt động, Nhóm người dùng, Phiếu thu.

## Chưa kiểm
- Selftest chưa chạy (không có assert về độ dày viền/mũi tên).
- Rê chuột/mở danh sách combo: Windows có thể vẽ lại nút giữa hai lần WM_PAINT (nháy); theme tối; DPI 125/150%.
- Màn cảm ứng không dùng các control này nên không đổi.
