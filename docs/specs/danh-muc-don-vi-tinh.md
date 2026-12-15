# Spec: Danh mục Đơn vị tính

- Trạng thái: **ĐÃ DUYỆT** (Chiến 15/12 "làm danh mục ĐVT luôn đi"; §3 theo app gốc đã xem 15/12). Chiến chốt 14/12/2026: luật **như app gốc**. Base `b227e5a`.
- Loại: vừa. Không đổi cấu trúc DB.

## 1. Dữ liệu (đo trên bản chép DEMO.FDB 14/12)
- Bảng `DDONVITINH`: `ID, NAME, NOTE, STATUS, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE, AUTOID, SIMAGEID` + cột audit. Có `PARENTID/ITEMTYPE` → engine gốc cho dạng cây (thư mục).
- Cột tham chiếu ĐVT: `DMATHANG.DDONVITINHID`, `DMATHANG.DDONVITINHCHANID`, `TBAOGIACHITIET.DDONVITINHID`, `TDATHANGCHITIET.DDONVITINHID`, `TDONHANGCHITIET.DDONVITINHID`, `TINCHEBIEN.DDONVITINHID`, `TLUUTAMCHITIET.DDONVITINHID`.
- `POS_TAP_SRC_EXPORT/STABLEDESC` **không có** thư mục `DDONVITINH` → app gốc có thể không có màn danh mục ĐVT riêng (ĐVT thêm trong hộp mặt hàng). **Việc đầu tiên:** mở app gốc (báo Chiến trước, memory "Xin quyền bị app gốc che") tìm màn/menu ĐVT; tra `SMENU`, `STABLEDESC.NAME = 'DDONVITINH'`, `SCOLUMN` trên bản chép DATA.FDB.
  - Gốc **có** màn: làm theo đúng cột, hộp, luật xóa/trùng của gốc (ghi bằng chứng vào §3).
  - Gốc **không có** màn: dùng luật dưới (§2) và ghi vào `docs/khac-app-goc.md`.

## 2. Luật mặc định (khi gốc không có màn)
- Menu: Danh mục → "Đơn vị tính" (cạnh Danh mục mặt hàng); dạng lưới phẳng như các danh mục nhỏ (vd Tỉnh thành `specs/danh-muc-tinh-thanh`).
- Cột: Tên, Ghi chú, Số mặt hàng đang dùng.
- Hộp: Tên (bắt buộc, không trùng, so `UNICODE_CI_AI` như các danh mục khác), Ghi chú.
- Sửa tên: cho phép; mọi nơi hiển thị đọc theo ID nên tự đổi. Bill đã in giữ nguyên.
- Xóa: theo luật thùng rác (`thung-rac-danh-muc.md`). Xóa vĩnh viễn chặn khi còn bất kỳ tham chiếu ở §1, nêu số dòng từng nơi.
- Quyền: dùng quyền của Danh mục mặt hàng.
- Combo ĐVT trong hộp mặt hàng: thêm mục "Thêm đơn vị tính..." mở hộp này (nếu chưa có cách thêm).

## 3. Bằng chứng app gốc
- 14/12 (Claude, bản chép DATA.FDB): `STABLEDESC` **có** dòng `DDONVITINH` (ID `e66503ab-cde7-4e9d-a3ff-be63506d1283`), trái với ghi chú §1 dựa trên POS_TAP_SRC_EXPORT. `SMENU` **không có** mục nào tên chứa "vị tính" hoặc thao tác trỏ ĐVT.
- Chưa xem được giao diện app gốc: điều khiển chuột bị chặn ("pointer is not where Claude moved it"), lần thứ hai trong ngày. Cần Chiến xem tay: menu Kho hàng / Danh mục có màn ĐVT không; hộp mặt hàng thêm ĐVT thế nào; xóa ĐVT đang dùng báo gì.
- Chưa đủ bằng chứng nên **chưa giao agy**.
- **15/12 (Claude, mở app gốc bản chép, Admin):**
  - Không có menu ĐVT. Ô "ĐVT bán, định lượng" trong hộp mặt hàng có thanh **Thêm / Tải / Danh mục**; "Danh mục" mở hộp "Đơn vị tính" ("Cho phép bạn quản lý và chỉnh sửa danh mục đơn vị tính"): Thêm mới ▾ (Thêm mới, Thêm thư mục, Thêm thư mục con, Thêm phân cách), Xóa, Chỉnh sửa, Làm mới, Thùng rác; ô **"Giá trị mặc định"** (= ĐVT điền sẵn khi thêm mặt hàng; lưu `STABLEDESC.DEFAULTID` như Tỉnh thành); danh sách có icon.
  - Hộp thêm: "Chỉnh sửa đơn vị tính" gồm **Tên đơn vị tính**, **Ảnh** (chọn icon thư viện), **Ghi chú**; nút Ghi dữ liệu / Thoát.
  - Trùng tên (gõ "LY" khi có "ly"): "Đơn vị tính 'LY' đã tồn tại trong hệ thống!".
  - Xóa: "Bạn có muốn chuyển Đơn vị tính 'ml' tới thùng rác không?" (không chặn vì đang dùng). Hộp "Thùng rác": "Dữ liệu Đơn vị tính bị xóa hoặc không dùng tới."; Khôi phục hỏi "Bạn có muốn khôi phục Đơn vị tính 'ml' không?".
  - Chưa thử: xóa vĩnh viễn ĐVT đang dùng (làm theo luật chung: "Không thể xóa Đơn vị tính '<tên>' vì còn N liên kết tới Đơn vị tính này.").
- **Làm theo gốc**, trừ: không làm thư mục/phân cách (dữ liệu hiện tại phẳng) → ghi `docs/khac-app-goc.md`. §2 (menu riêng, cột Số mặt hàng) không áp dụng.

## 4. Nghiệm thu
- [ ] Thêm "Ly lớn", trùng "ly lớn" bị chặn.
- [ ] Đổi tên ĐVT đang dùng: hộp mặt hàng hiện tên mới.
- [ ] Xóa ĐVT đang dùng ở mặt hàng/bill: bị chặn ở bước xóa vĩnh viễn (hoặc theo gốc), nêu nơi dùng.
