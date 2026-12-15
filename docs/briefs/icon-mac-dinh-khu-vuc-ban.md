# Brief: Icon mặc định khu vực/bàn (#8)

Yêu cầu: [yeu-cau-14-12-toi.md](../work/yeu-cau-14-12-toi.md) #8.

## Phát hiện
- Bảng `DBAN` không có cột biểu tượng (chỉ `ANH`, `IMAGEZOOM`); ô bàn ở Sử dụng dịch vụ vẽ biểu tượng của **khu vực** (`DKHUVUC.DBIEUTUONGID`), như app gốc (`LoadKhuVuc` lấy `ANH` của `DBIEUTUONG`). App gốc: khu vực mới `Shared.GetIcon()` theo loại phần mềm (No1Lib, không có source).
- "Table" là dòng `DBIEUTUONG` (không phải ảnh `SIMAGE`).

## Quyết định (Claude chọn, theo yêu cầu "Khu vực: Claude chọn")
- Khu vực mới: chọn sẵn biểu tượng **"Table"** vì ô bàn vẽ bằng biểu tượng khu vực, chọn "Table" thì bàn hiện hình bàn đúng ý "bàn: ảnh Table". Người dùng đổi được trước khi lưu.
- Bàn mới (cả Thêm nhanh): không ghi gì (không có cột); hình bàn đến từ khu vực.
- Khu vực đang trống biểu tượng: sơ đồ bàn hiện "Table", không ghi CSDL.

## Đã làm (Claude, chưa commit)
- Patch `D:\fnb-claude\patches\icon-mac-dinh-khu-vuc-ban.patch` (base `f124920`, 6 file, +63/−3): `Data/DefaultIcons.cs`, `AreaIconReader.FillWithDefault`, `ServiceOrderRepository` gọi nó, `AreaEditDialog` chọn sẵn "Table" khi thêm mới.

## Kiểm
- Build đạt; Test-Rules ĐẠT. Ảnh trước/sau sơ đồ bàn (khu vực trống biểu tượng).
- Thử ghi `DBAN.DBIEUTUONGID` thì lỗi "Column unknown" → bỏ hướng đó.

## Còn lại / chưa kiểm
- Chưa bấm tay hộp Thêm khu vực (script không dựng được hộp này): mở Thêm khu vực phải thấy "Table" đã chọn.
