# Công nợ: bộ lọc ẩn hết + thanh trạng thái chỉ tên file (20/12/2026)

Chiến chốt: màn Công nợ KH/NCC chưa thiết lập thì ẩn hết ô lọc (cấu hình trống như app gốc); thêm ô trong hộp "Thiết lập bộ lọc" thì mới hiện. Không mở app gốc.

## Đã làm (chưa commit)
- `DebtListView.BuiltInFilters.cs` (mới): "Tìm kiếm" và "Chỉ hiện khách/NCC còn nợ" thành tiêu chí riêng (Id cố định, `_TIMKIEM`, `_CHICONNO`), gắn bằng `BindControl`.
- `DebtListView.cs`: bỏ khung vẽ cứng; ô tích mặc định bỏ tích (chưa cấu hình = hiện mọi khách, kể cả không nợ).
- `CatalogFilterService.Load` + `DocumentListFilter`: thêm `ShowBuiltInsWhenUnset` (mặc định true, các màn khác không đổi).
- `MainForm.cs`: ô "CSDL:" chỉ tên file. `MainForm.AutoBackup.cs`: "Đã sao lưu:" chỉ tên file.

## Kiểm
- Build bằng `dotnet msbuild` (MSBuild.exe của VS ở `D:\VisualStudioInstallation` đang mất) ra thư mục tạm: qua, không cảnh báo mới. `Test-Rules.ps1` ĐẠT.
- Chưa chạy app, chưa chạy selftest (`SelfTest.Debt.Ui` còn giả định ô tích mặc định bật, sẽ lệch).

## Còn lại
- Các màn khác vẫn hiện sẵn tiêu chí riêng khi chưa thiết lập (Tồn kho...). "Toàn bộ" chưa duyệt từng màn.
- File phụ `_HDDT/_TRAM/_APPFOOD` nằm cạnh DB theo thiết kế; thư mục `SAOLUU_TR...` trên máy bạn chưa rõ nguồn.
