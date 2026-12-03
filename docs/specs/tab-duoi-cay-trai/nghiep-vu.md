# Nghiệp vụ

Quay lại [`index.md`](index.md). Đã đối chiếu app gốc 03/12/2026 (P0); chỗ chưa thấy ghi **[CHƯA XEM]**.

## 1. Danh sách tab của một màn
1. Mọi bảng có cột `SCOLUMN.REFTABLEID` trỏ tới bảng đang xem, **mọi `TABLETYPE` trừ liên kết (LINK)**, xếp theo `DESCRIPTION`. Bản đang có chỉ lấy loại 3, 4 nên thiếu tab "Voucher" ở Khách hàng.
2. Bảng có form (`SFORM.FORMTYPE = 0`, `STATUS = 30`) thì mỗi form một tab (tên form, kèm `LOAI`); không có thì một tab tên `DESCRIPTION`.
3. Bảng con (`TABLETYPE = 4`) có bảng cha khác bảng đang xem thì lấy tên và form của bảng cha.
4. Danh sách tab bị ẩn và cấu hình tab (`TABLEID`, `CAPTION`, `DATA`): **màn danh mục** lấy ở `STABLEDESC` (`REFCONFIG`, layout của bảng); **màn phiếu** lấy ở form quản lý (`SFORM.REFCONFIG`, `SFORM.AELAYOUT`). Ví dụ Danh mục phiếu chi có tab "Chi tiết thanh toán" dù `STABLEDESC` ẩn nó.
5. `CAPTION` đổi tên tab ("Nhập kho chi tiết"). Tab bảng cha (như "Khu vực") lấy tên `DESCRIPTION` của bảng cha.

## 2. Dòng của một tab
| Bảng tham chiếu | Lưới hiện bảng nào | Điều kiện |
|---|---|---|
| Không phải bảng con | chính nó | cột trỏ = dòng chủ |
| Bảng con của chính bảng đang xem | bảng con | cột trỏ = dòng chủ |
| Bảng con của bảng **khác** | **bảng cha** | `EXISTS (bảng con WHERE <cha>ID = cha.ID AND cột trỏ = dòng chủ)` |

- Tab có `LOAI >= 0` thêm `LOAI = <loai>` trên bảng đang hiện.
- Bảng đang hiện chỉ lấy `STATUS = 30`. Trong `EXISTS` không lọc `STATUS` của bảng con (như app gốc).
- Sắp xếp: bảng có `NGAY` thì `NGAY DESC, TIMECREATED DESC` **[CHƯA XEM]**; không có thì `NAME`.
- Chưa chọn dòng chủ thì tab rỗng.

Đã thấy ở P0: phiếu chi có `TTHUCHI.TDONHANGID` = phiếu nhập hiện ở tab "Phiếu chi" **thứ hai**; tab "Phiếu chi" thứ nhất (nối qua `TCHITIETTHANHTOAN`) rỗng. Tab "Hóa đơn nhà hàng" thứ hai của Bàn (nguồn `TDONHANGGIO`) hiện cột hóa đơn: bản đang có hiện dòng giờ là sai.

Tab "Khu vực" của Mặt hàng: bảng con `DMATHANGMACDINH` của `DKHUVUC`, nên hiện các khu vực có mặt hàng mặc định đó.

Màn nào có tab đều không có trường hợp hai cột cùng trỏ về bảng chủ mà tab không bị ẩn (Kho hàng, Nhân viên không có tab). Nếu gặp, ghép bằng **OR** và ghi vào brief.

## 3. Cột của lưới tab
- Lấy cột `SCOLUMN` của bảng đang hiện, bỏ `CONTROLTYPE` là `RadioButton`, `Image`, `NotShow`.
- Có cấu hình (layout form quản lý cùng bảng và `LOAI`, hoặc cấu hình tab ở §1.4) thì ẩn cột `USE = 0`.
- **Thứ tự cột = thứ tự dòng trong layout** (khớp app gốc ở tab Phiếu nhập kho và Phiếu chi). Không có layout thì theo thứ tự siêu dữ liệu.
- Tiêu đề = `CAPTION`; định dạng theo `FORMAT` và kiểu cột.
- Cột tham chiếu hiện **tên** dòng được trỏ; bảng được trỏ có cột `SCOLUMN` `CODE` (như "Mã hàng") thì thêm cột mã trước cột tên, kể cả khi đã có layout.

## 4. Quyền và dữ liệu nhạy cảm
- Cột có `SCOLUMN.SFUNCTIONID` mà không có quyền Xem: **không đưa vào câu SELECT**. Không ẩn cột theo `ENABLECONFIGID`.
- Giá nhập, giá vốn theo quyền "Xem giá nhập". Không có quyền thì tab hóa đơn nhập (`TDONHANG`, `LOAI = 1`) bỏ mọi cột tiền.
- Tab của bảng có `STABLEDESC.SFUNCTIONID` mà không có quyền Xem thì không hiện.
- Người không phải admin chỉ thấy chứng từ thuộc cửa hàng, kho của mình, dùng đúng điều kiện đang dùng ở màn phiếu tương ứng.
- Tên bảng, tên cột từ siêu dữ liệu phải khớp `^[A-Z][A-Z0-9_]*$`; giá trị luôn truyền bằng tham số.

## 5. Cây bên trái của màn phiếu
- Gốc "Tất cả", nút "Chưa thiết lập", rồi các dòng đang dùng của bảng phân nhóm. Không có "Thùng rác".
- Chọn một dòng: lưới chỉ còn phiếu có cột phân nhóm bằng dòng đó. "Chưa thiết lập": cột trống. "Tất cả": không lọc.
- Cây và ô lọc cùng áp (AND).
- Nút `+` và bút chì mở hộp thêm, sửa sẵn có của danh mục đó, theo quyền của danh mục.
- Cây theo đúng giới hạn cửa hàng đang áp cho ô lọc cùng bảng.

| Màn | Cột phân nhóm | Đã thấy |
|---|---|---|
| Nhập kho | `DKHONHAPID` | cây kho |
| Xuất kho | `DKHOXUATID` | cây kho |
| Chuyển kho | `DKHOXUATID` (theo cấu hình) | cây kho; cột nào **[CHƯA XEM]** |
| Kiểm kê | `DKHONHAPID` | cây kho |
| Phiếu thu, Phiếu chi | `DLYDOTHUCHIID` | cây mọi lý do thu chi, không lọc theo thu hay chi (thấy ở phiếu chi) |

## 6. Ô lọc
| Màn | App gốc | Bản mới thiếu hoặc khác |
|---|---|---|
| Nhập kho | Ngày, Kho nhập, Nhân viên nhập, Nhà cung cấp. Mặc định "Tháng này" | thiếu Nhân viên nhập; mặc định đang 30 ngày |
| Xuất kho | Ngày, Nhân viên xuất, Kho xuất. 30 ngày | thiếu Nhân viên xuất; thừa Nhà cung cấp (bỏ ô lọc) |
| Chuyển kho | Ngày, Kho nhập, Kho xuất, Nhân viên nhập, Nhân viên xuất. 30 ngày | thiếu hai ô nhân viên |
| Kiểm kê | Ngày, Kho nhập. 30 ngày | đủ |
| Phiếu thu, chi | Ngày, Cửa hàng. 30 ngày | đủ |

- "Tháng này": ngày 1 đến ngày cuối tháng hiện tại.
- Ô "Tìm kiếm" giữ nguyên.
- Ô nhân viên chỉ liệt kê nhân viên thật đang dùng (luật ở [`../nhan-su-cay.md`](../nhan-su-cay.md)).
