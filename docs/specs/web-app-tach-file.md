# Tách web app Order từ xa ra file thật

- Trạng thái: **ĐÃ DUYỆT** 09/12/2026 (Chiến trả lời "có, làm đi" cho đề xuất tách file trong chat). Spec này chỉ đổi cấu trúc, không đổi nghiệp vụ.

## Bối cảnh

Hiện nay HTML, CSS và JS của web app điện thoại nằm trong các chuỗi hằng C# ở `Kazuko_FnB.Services/Remote/Web/RemoteWeb*.cs`. Cách này có mấy bất tiện:
- Không có tô màu, không có kiểm lỗi JS khi viết.
- Sửa một dòng CSS cũng phải build lại.
- Khó dùng lại khi làm bản web sau này.

Lý do trước đây không dùng EmbeddedResource là do Claude tự đặt trong prompt. Đó không phải quy định của dự án.

## Mục tiêu

- Giao diện web là các file `.html`, `.css`, `.js` thật, nằm trong `Kazuko_FnB.Services/Remote/WebApp/`.
- **Bản phát hành:** các file này nhúng vào `Kazuko_FnB.Services.dll` dạng EmbeddedResource. Khi cài vẫn chỉ có DLL, không có file rời.
- **Bản Debug (F5):** server đọc thẳng file trong thư mục nguồn. Sửa xong chỉ cần tải lại trang trên điện thoại, không phải build.
- Giao diện, hành vi và API giữ y nguyên.

## Phạm vi

**Làm:**
- Cấu trúc thư mục:
  ```
  Remote/WebApp/
    index.html       trang app, có chỗ giữ chỗ {{STORE_NAME}}, {{INVALID_MSG}}
    invalid.html     trang báo sai mã kết nối, có {{INVALID_MSG}}
    css/base.css     nội dung RemoteWebCss.Styles
    css/order.css    nội dung RemoteWebCssOrder.Styles
    js/core.js, js/order-dialogs.js, js/order-ui.js, js/order-actions.js,
    js/order.js, js/transfer.js, js/pay.js     (đúng thứ tự nạp hiện nay)
  ```
- Nội dung CSS và JS được chép **nguyên văn** từ chuỗi hằng. Claude chép bằng script, không gõ lại tay.
- `index.html` nạp CSS bằng `<link>` và JS bằng 7 thẻ `<script src>` theo đúng thứ tự trên. Mỗi file JS là một IIFE tự đóng nên tách thẻ không đổi hành vi.
- Lớp mới `RemoteWebAssets` (Services) lo phần đọc file:
  - Ở bản Debug (`#if DEBUG`), đi ngược lên từ thư mục exe để tìm `Kazuko_FnB.Services/Remote/WebApp/index.html`. Tìm thấy thì đọc từ đĩa mỗi lần có yêu cầu.
  - Không tìm thấy, hoặc ở bản Release, thì đọc EmbeddedResource. Bản đọc từ resource được giữ lại trong bộ nhớ.
  - Chỉ phục vụ các file nằm trong danh sách cố định (whitelist), không ghép đường dẫn do client gửi lên.
- `RemoteOrderRouter`:
  - `GET /` giữ nguyên phần kiểm mã `k`. Đúng mã thì trả `index.html`, sai mã thì trả `invalid.html`. Tên quán và câu báo lỗi được thay vào chỗ giữ chỗ sau khi HtmlEncode.
  - Thêm `GET /app/<đường dẫn trong whitelist>`. Trả về đúng Content-Type, kèm `Cache-Control: no-cache`.
  - Đường dẫn ngoài whitelist trả 404.
  - Các file tĩnh này không cần mã `k`, vì không chứa dữ liệu quán. Các API vẫn kiểm mã như cũ.
- Xóa các file `RemoteWeb*.cs` cũ. Hằng `InvalidKeyMessage` chuyển sang `RemoteWebAssets`.
- Csproj Services: mỗi file trong thư mục là một `EmbeddedResource`, có `LogicalName` cố định dạng `KazukoWeb/<đường dẫn>`.

**Không làm:**
- Không đổi nội dung giao diện.
- Không đổi API `/api/...`.
- Không đổi `/theme.css`.
- Không dùng công cụ build JS (npm, bundler).

## Nghiệm thu

1. Build Debug và Release đều đạt, không có cảnh báo mới. Test-Rules đạt.
2. Nối các file CSS và JS mới theo thứ tự thì khớp từng ký tự với chuỗi hằng cũ (Claude kiểm bằng script).
3. F5 rồi quét QR: đăng nhập, sơ đồ bàn, gọi món, chuyển bàn, thanh toán chạy như trước. Sai mã `k` thì hiện trang báo lỗi.
4. Đang chạy Debug, sửa một dòng trong `css/order.css` rồi tải lại trang trên điện thoại thì thấy thay đổi, không phải build.
5. Bản Release chạy được khi không có thư mục nguồn bên cạnh (đọc từ resource).
6. `GET /app/../Kazuko_FnB.Services.dll` và các đường dẫn lạ đều trả 404.

## Rủi ro

- Điện thoại có thể giữ bản cũ trong bộ nhớ đệm. `Cache-Control: no-cache` xử lý việc này.
- Đường dẫn tìm thư mục nguồn ở bản Debug có thể sai nếu đổi chỗ thư mục output. Khi đó server lùi về đọc resource, không lỗi.
