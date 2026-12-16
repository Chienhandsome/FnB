# Giao diện

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 16/12/2026, gồm cả bỏ "Xuất excel"). Thay bản lưới cũ (Chiến chốt 16/12: "sửa lại theo như app gốc đi"; "không cần làm thư mục đâu").

## App gốc (xem 16/12, bản chép; ảnh `../img/danh-muc-kho-hang/`)

- Hộp nhỏ "Kho hàng", dòng phụ "Cho phép bạn quản lý và chỉnh sửa danh mục kho hàng".
- Thanh nút: Thêm mới ▾ (kho hàng, thư mục, thư mục con, phân cách), Xóa, Chỉnh sửa, Mở rộng/Thu gọn, Thùng rác. Dưới là ô "Giá trị mặc định", rồi cây chỉ có **ảnh + tên**. Nút Thoát. Không có lưới, thẻ "Thông tin", xuất Excel.
- Menu chuột phải: Thêm mới, Thêm con, Chỉnh sửa, Sắp xếp theo, Refresh, Sao chép, Mở rộng, Thu gọn, Xóa, Đổi tên, Thùng rác, Biểu tượng, Thuộc tính.
- "Giá trị mặc định" ghi `STABLEDESC.DEFAULTID`. Đã đặt một kho khác kho của cửa hàng: **Phiếu nhập mới và Khu vực mới vẫn điền kho của cửa hàng** (`DCUAHANG.DKHOHANGID`). Chỗ nào dùng giá trị mặc định thì chưa thấy.

## Bản mới làm

- Mở từ menu KHO HÀNG > Danh mục kho hàng **và** từ nút "Danh mục" cạnh ô chọn Kho: cùng một hộp.
- Hộp gọn (khoảng 520×600 ở 96 DPI, co giãn được), khuôn `UnitCatalogView`. Bỏ cây "Nhóm kho hàng", lưới 4 cột, thẻ "Thông tin".
- Nút: Thêm mới, Xóa, Chỉnh sửa, Làm mới, Thùng rác; ô "Giá trị mặc định"; danh sách **phẳng** ảnh + tên; chân hộp "Đóng". Insert, F4, Del; nhấp đôi là Sửa; chuột phải: Thêm mới, Chỉnh sửa, Xóa, Tải lại.
- "Giá trị mặc định": đọc, ghi `STABLEDESC.DEFAULTID`; xóa kho đang làm mặc định thì để trống. **Không** đổi cách điền kho ở màn khác.
- Quyền, luật xóa (chặn khi còn dùng, chặn kho cuối), Thùng rác, lưu vết: giữ như đang có. Chỉ có quyền Xem: mở chỉ đọc.
- Hộp Thêm/Sửa: giữ `WarehouseEditDialog` (Tên, Ảnh, Cửa hàng chọn sẵn, Cho phép âm kho, Ghi chú). Không cuộn dọc.

## Khác app gốc (có chủ đích)

- Không thư mục, thư mục con, phân cách (Chiến chốt 16/12), nên không có Mở rộng/Thu gọn, Thêm con.
- CSDL dùng chung: dòng thư mục/phân cách app gốc đã tạo (`ITEMTYPE` 1, 2) bị **bỏ qua** ở hộp này và mọi ô chọn, bộ lọc kho; kho nằm trong thư mục vẫn hiện.
- Không làm Sắp xếp theo, Sao chép, Đổi tên tại chỗ, Biểu tượng, Thuộc tính.
- Bỏ "Xuất excel" đang có ở bản mới (app gốc không có; Chiến duyệt 16/12).

## Nghiệm thu

- [ ] Menu và nút "Danh mục" mở cùng một hộp đúng bố cục trên; không cuộn dọc ở 1366×768; đổi bảng màu thì đổi theo.
- [ ] Đặt, xóa trống giá trị mặc định: `STABLEDESC.DEFAULTID` đúng; xóa kho mặc định thì về trống.
- [ ] CSDL có thư mục kho: thư mục không hiện như một kho ở bất kỳ ô chọn nào.
