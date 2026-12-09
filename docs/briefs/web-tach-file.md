# Tách web app Order từ xa ra file thật

Spec: `docs/specs/web-app-tach-file.md`. Đã push `b1f845d`, issue #98.

## Đã làm
- Giao diện web nằm ở `Kazuko_FnB.Services/Remote/WebApp/`: `index.html`, `invalid.html`, `css/*.css`, `js/*.js`. Sửa giao diện thì sửa trực tiếp ở đây.
- `Remote/RemoteWebAssets.cs` đọc các file này:
  - Bản Release đọc từ EmbeddedResource `KazukoWeb/<đường dẫn>`.
  - Bản Debug đọc thẳng thư mục nguồn (dò ngược tối đa 8 cấp từ thư mục exe).
- Route `/app/<file>` chỉ trả các file trong whitelist. Thêm file mới thì phải làm cả 3 việc:
  - thêm vào whitelist trong `RemoteWebAssets`;
  - thêm `EmbeddedResource` vào csproj;
  - thêm thẻ `<script>` hoặc `<link>` vào `index.html`.

## Lưu ý quy trình
- Bước kiểm phạm vi (`tools/agy/Test-AgyScope.ps1`) chặn mọi thay đổi csproj ngoài `<Compile>`. Lần này Chiến cho push, Claude push tay.
- Đề xuất cho phép `EmbeddedResource` khi spec có nêu. Việc sửa `tools/agy/` phải trình diff và chờ Chiến bảo "go".

## Chưa kiểm
- F5 rồi quét QR chạy cả luồng.
- Sửa CSS rồi tải lại trang xem có đổi ngay không.
- Chạy bản Release.
