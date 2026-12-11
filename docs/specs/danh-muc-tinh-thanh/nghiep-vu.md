# Nghiệp vụ

Nguồn: [APP] thao tác trên bản chép app gốc 11/12/2026; [DB] đọc `DATA.fdb` của bản chép sau khi thao tác.

## Dữ liệu `DTINHTHANH` [DB]

| Cột | Ghi |
|---|---|
| `ID` | GUID chữ |
| `NAME` | bắt buộc, 255, `UNICODE_CI_AI` |
| `NOTE` | 255 |
| `STATUS` | 30 = đang dùng; 0 = trong thùng rác của app gốc |
| `ITEMTYPE` | 0 = tỉnh thành (1 = thư mục của app gốc, bản mới không dùng) |
| `PARENTID`, `PARENTDIR` | bản mới luôn để trống |
| `SORTORDER` | dòng đầu `ZZZZ`, dòng sau `ZZZa` (cùng kiểu `DPHUONGTHUCDAT`) |
| `AUTOID` | MAX + 1 |
| `SIMAGEID` | ảnh biểu tượng, để trống được |
| `USERCREATEDID`, `TIMECREATED`, `USERMODIFIEDID`, `TIMEMODIFIED` | như các danh mục khác |

Nơi tham chiếu: `DKHACHHANG.DTINHTHANHID`, `DCHITIEUCHITIET.DTINHTHANHID`.

## Quyền

`STABLEDESC` của `DTINHTHANH` không gắn `SFUNCTIONID` [DB]: ai mở được dialog Khách hàng đều thêm, sửa, xóa được. Bản mới giữ y vậy. Dialog khách ở chế độ chỉ đọc thì không hiện thanh chân.

## Quy tắc

1. Tên bắt buộc, cắt khoảng trắng đầu cuối.
2. Trùng tên (không phân biệt hoa thường và dấu) trong các dòng `STATUS = 30` thì chặn: `Tỉnh thành '<tên>' đã tồn tại trong hệ thống!` [APP]. So trên toàn bảng.
3. Các tỉnh ngang nhau, không phân cấp (Chiến chốt 11/12). Chỉ hiện `ITEMTYPE` 0 hoặc trống; tỉnh app gốc đặt trong thư mục vẫn hiện, phẳng. Sửa tên không đụng `PARENTID`, `PARENTDIR`, `SIMAGEID` sẵn có.
4. Xóa là **xóa hẳn** (luật bỏ thùng rác, chốt 21/11 và 07/12), hỏi trước: `Bạn có muốn xóa Tỉnh thành '<tên>' vĩnh viễn khỏi hệ thống không?`
5. Chặn xóa khi được hai bảng trên tham chiếu hoặc còn dòng `STATUS = 30` nhận nó làm cha (dữ liệu từ app gốc); dùng `ReferenceChecker.BlockedMessage`.
6. Chỉ hiện dòng `STATUS = 30`. Dòng app gốc đã bỏ thùng rác (`STATUS = 0`) không hiện.
7. Khách đang giữ một tỉnh không còn hiện thì mở sửa rồi lưu không được làm mất `DTINHTHANHID`.
8. Ghi lưu vết thêm/sửa/xóa theo cách các danh mục khác đang làm.

## Đã thấy ở app gốc [APP]

- Danh mục trống: ô xổ ra 3 nút Thêm / Tải / Danh mục.
- Đã có dữ liệu: ô xổ ra dạng cây, kèm "Tạo mới Tỉnh thành" và "Danh mục Tỉnh thành".
- Màn danh mục: Thêm mới (tỉnh thành, thư mục, thư mục con, phân cách), Xóa, Chỉnh sửa, Thùng rác, ô "Giá trị mặc định", cây.
- Xóa hỏi: `Bạn có muốn chuyển Tỉnh thành '<tên>' tới thùng rác không?`
- Menu chính không có mục Tỉnh thành đang bật: danh mục mở từ ô chọn.

## Chỗ làm khác gốc

| App gốc | Bản mới |
|---|---|
| Thùng rác | xóa hẳn |
| Cây, thư mục, thư mục con | danh sách phẳng |
| Ô đã có dữ liệu đổi sang menu cây | luôn là danh sách phẳng + 3 nút |
| Thêm phân cách, chọn Ảnh | chưa làm (Q2); dữ liệu sẵn có được giữ nguyên |
