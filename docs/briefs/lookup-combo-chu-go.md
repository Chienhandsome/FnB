# Brief: ô chọn danh mục nhận chữ gõ (12/12/2026)

Base `305deffdc72b9cc2e5557c525003de4c39f1f531`. Chưa commit. Patch: `lookup-combo-chu-go.patch` (gốc repo, không commit).

## Lỗi (sếp báo sau khi cài bằng Setup.exe)
Hộp Mặt hàng: gõ "cái" vào ĐVT bán rồi Lưu thì báo "Trường ĐVT bán không được trống"; rời ô thì chữ bị xóa trắng.
Nguyên nhân: `LookupCombo` (DropDown, gõ được) chỉ coi là đã chọn khi `SelectedItem` có giá trị; gõ đủ tên không đặt `SelectedItem`.
`ClearUnmatchedText` lúc rời ô xóa luôn chữ dù trùng tên mục. CSDL mẫu có đủ 12 ĐVT, không phải lỗi dữ liệu.

## Đã sửa
- `Controls/LookupCombo.Footer.cs`: `FindItemByText` (trùng tên, bỏ khoảng trắng hai đầu, không phân biệt hoa thường), `CommitTypedText` chọn mục trước khi `ClearUnmatchedText` xét xóa.
- `DynamicForm.cs`: `Selected` trả mục trùng chữ gõ khi chưa chọn (Ctrl+L lúc con trỏ còn trong ô).
- Áp cho mọi `LookupCombo` (nhóm hàng, khách, NCC, kho...), không riêng ĐVT.

## Đã kiểm
MSBuild Debug đạt; `Test-Rules.ps1` ĐẠT; `git apply --check` trên main sạch đạt. Không chạy selftest.

## Chưa kiểm (bấm tay)
- Mặt hàng mới: gõ "cái" vào ĐVT, Ctrl+L ngay -> lưu được, ĐVT đúng.
- Gõ "CÁI" rồi Tab -> ô hiện "cái", nhãn "(/1 cái)" cập nhật.
- Gõ chữ không có trong danh sách rồi Tab -> ô bị xóa như cũ, Lưu báo trống.
- Gõ dở "cá" (có cả "cái" và "cái thùng") -> không tự nhảy giữa chừng.
- Thử một ô khác dùng chung: nhóm hàng, khách ở phiếu thu.
