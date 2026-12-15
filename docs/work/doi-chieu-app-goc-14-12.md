# Đối chiếu app gốc 14/12 (đọc mã + bản chép DB, chưa xem màn)

Nguồn: `POS_TAP_SRC_EXPORT` và bản chép `POS TAP/Database/DATA.fdb` lúc 22:xx 14/12. App gốc chạy quyền admin nên chưa điều khiển được: mục cuối ghi các ảnh cần Chiến chụp.

## 1. Điều chỉnh hóa đơn

- `SMENU`: "Điều chỉnh hóa đơn" (`MENUCODE = DieuChinhHoaDon`, OPERATION 4 = tab, cha HOẠT ĐỘNG) mở **cùng form** "Quản lý bán hàng nhà hàng", đặt `HoaDonMode.DieuChinhHoaDon`.
- Mã gốc ở chế độ này (`Quản lý bán hàng nhà hàng/code.cs` 68–75, `Hóa đơn nhà hàng/code.cs` 109–135, 260–277):
  - Ẩn Hủy phiếu; khóa ô ngày (cố định ngày giao dịch).
  - Ẩn Chuyển bàn, Gộp bàn, Thống kê, Giảm, Xóa, Đổi giá bán, Giảm 1, Ghi chú, CK, Theo nhóm, Đặt số lượng; khóa ô ghi chú bill và khung tổng cộng (`pnlTongCong`).
  - Hiện nút **"Trả đồ"** (nút Kiểm đồ đổi chữ).
  - Phần đầu bill khóa hết; có quyền `ThayDoiKhachHangTrongDieuChinhHoaDon` thì chỉ mở ô Khách hàng.
- FnB (`OrderModePolicy` + `SalesManageView.Render.cs`): cùng luật trên (ngày khóa, ẩn Hủy phiếu, ẩn nút sửa dòng, nút Trả đồ, khách theo quyền). **Không thấy lệch luật** trong mã. Chỗ "khác app gốc" Chiến thấy nhiều khả năng là bố cục/vị trí nút → cần ảnh gốc (mục 6).

## 2. Loại mặt hàng (hộp thêm/sửa mặt hàng)

- `DLOAIMATHANG` (bản chép): 0 Mặt hàng kiêm vật tư, 1 Mặt hàng pha chế, 2 Nguyên vật liệu, 3 Mặt hàng mở, 4 Combo, 5 Combo mở, 6 Dịch vụ, 7 Dịch vụ theo giờ. Cột cờ: `COBANHANG`, `COTONKHO`, `CODINHLUONG` (vd NVL: bán 0, tồn 30; pha chế: tồn 0, định lượng 30).
- **Lạ:** có dòng thứ 9 `NAME = "vav"`, ID GUID, `TIMECREATED 14/12/2026 14:13:56`, không có `ITEMTYPE`/`SIMAGEID`, `COTONKHO 30`, `CODINHLUONG 30`. Dòng này nằm trong **DATA.fdb gốc** (`POS TAP/Database`) → có thể bản mới đã chạy trỏ vào DB gốc, hoặc thử bằng app gốc. Chiến xem có cần xóa không (em không sửa DB gốc).
- Hộp mặt hàng gốc (`STABLEDESC/DMATHANG/code.cs`):
  - 5 nút chọn: Kiêm vật tư / Mở / Pha chế (= định lượng) / Vật tư nguyên liệu / **Khác** → khi chọn Khác mới hiện combo `lueDLOAIMATHANGID` (lọc bỏ ID 0–3, tức chỉ Combo, Combo mở, Dịch vụ, Dịch vụ theo giờ + loại thêm tay).
  - Mặt hàng mới mặc định Kiêm vật tư. Combo + có tính tiền giờ → hiện "Giờ hát combo".
  - Lưu: Kiêm vật tư/NVL/Dịch vụ mà có dòng định lượng → chặn "Mặt hàng này không có vật tư / định lượng đi kèm"; Pha chế/Combo/Combo mở không có dòng → "Vui lòng nhập vật tư/định lượng cho mặt hàng"; Combo chứa NVL → chặn; Combo mở → cảnh báo "mới hỗ trợ ở giao diện quản trị". SL định lượng ≤ 0 hoặc thiếu vật tư → chặn.
  - Thêm dòng định lượng vào mặt hàng loại không có định lượng (`CODINHLUONG = 0`) → tự chuyển sang Pha chế.
  - Đơn vị chẵn trùng đơn vị lẻ → chặn; có cả hai thì bật ô Quy đổi và dòng "(1 <chẵn> = n <lẻ>)".
- Việc tiếp: so với hộp mặt hàng FnB (chưa làm trong đợt này; cần ảnh gốc từng loại để so bố cục).

## 3. Thùng rác

- Không có mục menu "Thùng rác" trong `SMENU`; mã xuất không có chuỗi "Thùng rác"/"Khôi phục". Quy ước `STATUS = -30` nằm trong No1Lib (đã ghi ở spec `thung-rac-danh-muc.md` §1); `No1Lib.Sys` bị làm rối nên không đọc được nút/hộp thùng rác. **Phải xem màn gốc** (spec đó §2 đã liệt kê từng danh mục cần xem).

## 4. Đơn vị tính

- `STABLEDESC` có dòng `DDONVITINH` (ID `e66503ab…`), `SMENU` **không** có mục ĐVT (khớp ghi chép trong `danh-muc-don-vi-tinh.md` §3). Dữ liệu: 12 ĐVT (ly, kg, đĩa, quả, suất, cái, chai, gói, hộp, ml, g, giờ).
- Hộp mặt hàng gốc dùng 2 combo `lueDDONVITINHID` (lẻ), `lueDDONVITINHCHANID` (chẵn) + form "Chọn đơn vị tính" (SFORM `2fadd182`). Có `STABLEDESC` nên nhiều khả năng sửa ĐVT qua hộp danh mục chung của No1Lib mở từ combo → cần ảnh.

## 5. Mục đích đặt

- `STABLEDESC` có dòng `DMUCDICHDAT` (ID `e9ce97bb…`; bản xuất mã không có thư mục vì bảng không có mã riêng). `SMENU` không có mục. Dữ liệu: Tiệc cưới, Sinh nhật, Kỷ niệm ngày cưới, Liên hoan cuối năm, Thành lập công ty, Liên hoan công ty.
- Hộp Đặt hàng gốc (`STABLEDESC/TDATHANG`): `lueDMUCDICHDATID` là `No1LookupEdit` thường (226×21), không có mã riêng. Theo dõi đặt phòng đọc tên mục đích theo ID.
- Kết luận tạm: giống ĐVT — danh mục không có menu, quản lý (nếu có) qua combo của No1Lib. Đề xuất cho ô "Mục đích" bản mới: màn danh mục nhỏ (Tên, trạng thái) mở dạng hộp thoại từ thanh Thêm/Tải/Danh mục; nếu ảnh gốc cho thấy combo không có cách thêm thì chỉ gắn nút Tải.

## 6. Ảnh nhờ Chiến chụp (app gốc)

1. Điều chỉnh hóa đơn: cả màn với một bill có 2–3 dòng (để so bố cục nút).
2. Hộp thêm mặt hàng: chọn lần lượt Kiêm vật tư, Pha chế, Khác → Combo (3 ảnh).
3. Ô Đơn vị tính trong hộp mặt hàng: bấm nút cạnh combo (nếu có) / nháy phải combo → ảnh hộp mở ra.
4. Ô Mục đích trong hộp Đặt hàng: như trên.
5. Một danh mục (Khách hàng): xóa 1 dòng thử → ảnh hộp hỏi, rồi ảnh chỗ xem thùng rác (nếu có).
