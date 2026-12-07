# Nghiệp vụ: ba nút của thanh chân

Chiến chốt 07/12/2026. Ví dụ để so với app gốc: Sử dụng dịch vụ → sửa → combobox Khách hàng → Danh mục.

## 1. Liên kết combo với danh mục

Mỗi `LookupCombo` có một **liên kết danh mục** (có hoặc không). Không có liên kết thì **không hiện thanh chân** và combo chạy như cũ. Liên kết gồm:
- tên danh mục (để làm tooltip, tiêu đề dialog);
- hàm **nạp danh sách** (chính hàm đang dùng để đổ `SetItems`, lấy từ repository của danh mục);
- hàm **mở dialog Thêm mới** của danh mục, trả về `Id` mục vừa lưu (hoặc `null` nếu hủy);
- hàm **mở màn danh mục** trong dialog;
- quyền Thêm và quyền Xem của danh mục đích (lấy từ `FunctionPermissions` của chức năng tương ứng, [`SecurityModels.cs`](../../../Kazuko_FnB/Kazuko_FnB.Domain/SecurityModels.cs)).

## 2. Ba nút

| Nút | Hành vi |
|---|---|
| **Thêm** | Đóng danh sách xổ, mở **dialog Thêm mới** của danh mục (modal, chủ là dialog chứa combo). Lưu xong (nút Lưu hoặc Lưu & thoát, dùng sự kiện `Saved` của `ThemedDialog`): nạp lại danh sách rồi **tự chọn mục vừa tạo**. Hủy hoặc không lưu: không đổi gì |
| **Tải** | Nạp lại danh sách từ CSDL, **giữ mục đang chọn** nếu còn tồn tại, mất thì bỏ chọn. Không mở dialog, không đóng dialog chứa combo |
| **Danh mục** | Mở **màn danh mục tương ứng dưới dạng dialog** (modal, đủ lớn, cùng màn `CatalogView` đang dùng, theo quyền của người dùng trên danh mục đó). Đóng dialog xong: nạp lại danh sách, **giữ mục đang chọn** nếu còn |

Dữ liệu đang nhập dở của dialog chứa combo **không bị mất** khi bấm bất kỳ nút nào.

## 3. Quyền (Chiến chốt 07/12: nút mờ theo quyền của danh mục đó)

- Không có quyền **Thêm** trên danh mục đích → nút Thêm mờ.
- Không có quyền **Xem** → nút Danh mục mờ.
- **Tải** luôn dùng được.
- Người dùng chỉ có quyền Xem: mở Danh mục ra thì màn ở chế độ chỉ đọc như khi vào danh mục từ menu.

## 4. Quy tắc chung

- Combo đang `ReadOnly` hoặc `Enabled = false` (dialog xem chỉ đọc) → không xổ ra được nên không có thanh chân.
- Sau Thêm hoặc Danh mục, mọi combo cùng danh mục trong **cùng dialog** cũng nạp lại (ví dụ `_unit` và `_bigUnit` cùng danh mục Đơn vị tính). Giữ mục đang chọn của từng combo.
- Mục đang chọn bị xóa trong Danh mục → combo bỏ chọn, dialog chứa combo ở trạng thái "có thay đổi" như khi người dùng tự bỏ chọn.
- Lồng dialog: Thêm hoặc Danh mục mở từ một dialog đang mở là bình thường (modal chồng modal), đóng lớp trên thì quay về đúng ô đã xổ. Không giới hạn độ sâu nhưng Danh mục mở từ chính một dialog Danh mục thì được (một combo trong màn danh mục lại có thanh chân).
- Lỗi nạp danh sách (DB lỗi): giữ danh sách cũ, báo bằng hộp thoại lỗi chuẩn (`Msg.Error`), không đổi chọn.
- Không ghi thêm lưu vết hoạt động riêng cho ba nút: dialog Thêm/Danh mục tự ghi như khi mở từ menu.

## 5. Ràng buộc kỹ thuật

- Không SQL trong View: hàm nạp và hàm mở dialog gọi service/repository đã có; thêm mới thì làm ở tầng Services/Data như các danh mục khác.
- Không đổi hành vi lưu của các dialog Thêm đã có ngoài việc dùng `Saved` (đã có trên `main`, commit `027c3fc`, `96604fc`, `9007830`).
