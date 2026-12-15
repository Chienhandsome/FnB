# Danh mục nhân viên dạng cây: thư mục, thư mục con, phân cách

- Trạng thái: **ĐÃ DUYỆT** (Chiến trả lời trong chat 28/11/2026: "Danh mục nhân viên làm dạng cây như app gốc"; xem `chien-chot-28-11.md` mục 3. Sửa 07/12/2026: Chiến chốt "bỏ luôn Thùng rác"; **đảo lại 14/12/2026**: có Thùng rác như gốc, xem `thung-rac-danh-muc.md`)
- Mở rộng `nhan-su-danh-muc.md` (các luật nhân viên, Cách tính lương, trùng tên/mã, chặn xóa khi đang dùng **giữ nguyên**). Chỉ thêm cấu trúc cây. Không đổi cấu trúc DB.
- Thùng rác (từ 14/12): xóa nhân viên/phân cách là chuyển vào thùng rác (`STATUS = -30`), xóa vĩnh viễn bằng Shift+Delete chỉ quản trị. Pane thư mục đang ẩn (Chiến 15/12): cây chỉ có "Tất cả" và "Thùng rác".

## 1. Dữ liệu (đã đọc DB bản chép app gốc sau khi Chiến tạo thử, 28/11)
Bảng `DNHANVIEN` dùng các cột cây có sẵn:

| Loại dòng | `ITEMTYPE` | `NAME` | `PARENTID` | `PARENTDIR` | `SORTORDER` | `STATUS` |
|---|---|---|---|---|---|---|
| Nhân viên | `NULL` (giữ như cũ) | tên | id thư mục cha, rỗng/`NULL` nếu ở gốc | `<PARENTDIR của cha><AUTOID của cha>:`, rỗng nếu ở gốc | xếp sau anh em cùng cha (`ZZZb`, `ZZZc`...) | 30 |
| Thư mục | **1** | tên | như trên | như trên | như trên | 30 |
| Phân cách | **2** | `___________` (11 dấu gạch dưới) | như trên | như trên | như trên | 30 |

Dòng `STATUS` khác 30 (`-30` = thùng rác, `0` do bản trước tạo) không hiện ở danh mục và ô chọn; dòng `-30` chỉ hiện trong nút "Thùng rác" cuối cây.

Ví dụ thật của gốc: Thư mục 1 (`ITEMTYPE 1`, `AUTOID 1`, `PARENTDIR ''`); Thư mục 2 con của nó (`PARENTID` = id Thư mục 1, `PARENTDIR '1:'`); nhân viên nằm trong Thư mục 1 (`PARENTDIR '1:'`). `AUTOID` = MAX + 1 toàn bảng. Làm đúng cách các repository dạng cây hiện có đã làm (`BookingMethodRepository`, `CustomerGroupRepository`) cho `PARENTDIR`, `SORTORDER`, `AUTOID`; không tự chế định dạng khác.

## 2. Màn Danh mục nhân viên
- Trái: cây **Tất cả** → thư mục → thư mục con (chỉ `ITEMTYPE = 1`, `STATUS = 30`). Chọn một thư mục hiện nhân viên của nó **và của thư mục con**; chọn Tất cả hiện toàn bộ nhân viên (kể cả nhân viên chưa có thư mục).
- Phải: lưới hiện tại (Mã, Tên, Điện thoại, ...) giữ nguyên cột và luật hiện có. Phân cách (`ITEMTYPE = 2`) hiện thành một dòng gạch trong lưới của thư mục chứa nó, không nhập liệu được, chỉ xóa được.
- Thanh công cụ: **Thêm mới ▾** gồm *Thêm nhân viên*, *Thêm thư mục*, *Thêm thư mục con* (mờ khi chưa chọn thư mục), *Thêm phân cách*; **Chỉnh sửa**, **Xóa**, **Làm mới** (như hiện tại). Nhân viên mới nằm trong thư mục đang chọn (Tất cả = ở gốc). Hộp Thêm/Sửa thư mục chỉ có ô **Tên** (bắt buộc, ≤ 255, không trùng tên thư mục anh em cùng cha, không phân biệt hoa thường và dấu).
- Mọi nơi khác của ứng dụng chọn/lọc nhân viên (ô chọn nhân viên ở phiếu chi, Tạm ứng, Thưởng phạt, Tính lương, Chấm công, Chi lương, Nhập kho, Sử dụng dịch vụ, báo cáo...) **chỉ lấy** `ITEMTYPE IS NULL OR ITEMTYPE = 0` và `STATUS = 30`: không bao giờ hiện thư mục, phân cách hay dòng `STATUS = 0`.

## 3. Xóa
- **Delete**, nút **Xóa**, menu **Xóa**: hỏi `RecycleText.MoveConfirm`, chuyển vào thùng rác (`STATUS = -30`). **Shift + Delete** (hoặc Xóa khi đang ở nút Thùng rác): xóa vĩnh viễn, chỉ quản trị. Khôi phục áp luật trùng Tên/Mã như khi lưu.
- Nhân viên đang được dùng ở dữ liệu khác: xóa vĩnh viễn bị **chặn** theo `nhan-su-danh-muc.md` (thông báo nêu từng nơi dùng và số lượng).
- **Thư mục:** chỉ xóa được khi rỗng (không còn mục `STATUS = 30` bên trong, kể cả thư mục con); còn thì chặn, nêu "Thư mục còn N mục bên trong".
- Trùng Tên/Mã khi thêm hoặc sửa chỉ so với nhân viên `STATUS = 30`.

## 4. Quyền
Dùng quyền hiện có của chức năng "Danh mục nhân viên": Thêm (thư mục, phân cách, nhân viên), Sửa (đổi tên thư mục, sửa nhân viên), Xóa (xóa nhân viên, thư mục, phân cách).

## 5. Tiêu chí selftest (mỗi ý một ca, tên ghi rõ)
1. Thêm thư mục, thư mục con, phân cách, nhân viên trong thư mục: đúng `ITEMTYPE` (1 / 1 / 2 / NULL), `PARENTID`, `PARENTDIR`, `SORTORDER`, `AUTOID` = MAX + 1, `STATUS 30`.
2. Chọn thư mục cha hiện nhân viên của cả thư mục con; Tất cả hiện hết; phân cách hiện thành dòng riêng.
3. Mọi truy vấn lấy nhân viên cho ô chọn/lọc ở nơi khác không trả thư mục, phân cách, nhân viên `STATUS 0`.
4. Xóa vào thùng rác rồi khôi phục được; xóa vĩnh viễn: nhân viên đang được dùng bị chặn và còn nguyên; thư mục không rỗng bị chặn đúng số lượng; phân cách và thư mục rỗng xóa được.
5. Quyền: không có quyền Xóa thì bị chặn.
6. Trùng Tên/Mã không tính dòng `STATUS = 0`; trùng tên thư mục anh em bị chặn.
7. Giao diện: màn mở được ở 1366x768 không cuộn dọc, cây và lưới đúng theo tiêu chí 2, nút Thêm mới ▾ đủ 4 mục, đổi theme không lỗi.
