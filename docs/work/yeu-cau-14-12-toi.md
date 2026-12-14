# Yêu cầu tối 14/12 (làm từ 10h, cùng phần còn lại hồi chiều)

Chiến trả lời 10 câu hỏi ngày 14/12. Ghi lại để phiên sau làm đúng.

| # | Việc | Chốt |
|---|------|------|
| 1 | Theme: học từ `temp/theme.txt` | Lấy 2 ý: đổi theme thì tạm dừng vẽ, đổi màu xong vẽ lại cả app 1 lượt; chọn lại đúng theme đang dùng thì bỏ qua. Giữ lưu theme theo máy như cũ. |
| 2 | Thêm theme màu hệ thống | Thêm 3 bộ: Xanh dương, Xanh lá, Tím (nền sáng). |
| 3 | Nút theo chuẩn (thanh nút danh mục MH, cột nút SDDV) | Claude commit+push giúp phần Chiến đang sửa dở trong `D:\Working\FnB` (trừ `.gbk`, `temp/`, ảnh) sau khi build + Test-Rules đạt. Sau đó Claude liệt kê màn lệch chuẩn, chia nhóm, **giao agy** từng nhóm. |
| 4 | Màn "Điều chỉnh hóa đơn" khác app gốc | Claude tự mở app gốc đối chiếu (chuột bị chặn thì nhờ Chiến chụp). |
| 5 | Loại mặt hàng trong hộp thêm/sửa MH | Đọc `DLOAIMATHANG` (bản chép) + mở app gốc xem hộp đổi theo từng loại. |
| 6 | Danh mục mở dạng dialog như gốc | Dò mã gốc + app gốc, **gửi danh sách duyệt** trước khi sửa. |
| 7 | Label đậm | Chỉ nhãn tên trường trước ô nhập, mọi màn/hộp thoại; không đụng lưới, ô nhập. |
| 8 | Icon mặc định | Khu vực: Claude chọn; bàn: ảnh "Table". Set khi tạo mới (cả Thêm nhanh) **và** hiển thị cho khu vực/bàn đang trống icon (không ghi DB). |
| 9 | Pane "Trạng thái & cài đặt" (Từ xa) | Đổi màu nút + icon, sắp lại. **Gửi mẫu duyệt trước.** |
| 10 | HĐĐT/AppFood theo `temp/lien-ket-hddt-appfood-kzpos-14-12.md` | Viết spec phủ **cả 12 điểm** mục 4 (webhook AppFood thay bằng đường offline đã có trong spec P2); Chiến duyệt rồi mới code. |
| 11 | Đăng nhập | Giữ màn đăng nhập tới khi app chính vẽ xong; đăng xuất thì đưa màn đăng nhập lên trên cùng. |
| 12 | Icon cây thư mục | Gắn icon (nếu nhóm có ảnh) cho mọi cây, theo cách `ItemSalesView.TreeImages.cs`. |

## Đã duyệt thêm (Chiến 14/12, tối)

- **#6 Danh mục dạng hộp thoại:** theo `SMENU.OPERATION` (3 = hộp thoại, 4 = tab). Sửa 4 mục FnB đang mở tab sang mở trong hộp thoại, giữ màn có sẵn: Tồn quỹ (`FundBalanceView`), Tồn kho ban đầu (`OpeningStockView`), Công nợ KH ban đầu, Công nợ NCC ban đầu (`OpeningDebtView`). "Cấu hình máy in theo khu vực", "Nhập dữ liệu từ hệ thống cũ" chưa có màn: khi làm thì dùng hộp thoại.
- **#9 Pane Trạng thái & cài đặt:** công tắc lớn "Order từ xa" + khung trạng thái đổi màu (xanh lá chạy / xám tắt / đỏ lỗi); nhóm Kết nối, Quản lý có icon; chỉ "Lưu" (cổng) là nút cam đặc, còn lại nút viền cam, "Hướng dẫn" nền nhạt; "Đổi mã kết nối" chữ đậm màu hơn.
- **#2 Màu 3 theme** (tiêu đề lưới / nút chính / nền nhấn / nền màn): Xanh dương `#1E63C4 #2F7AE0 #DBE8FA #F6F9FE`; Xanh lá `#137A55 #1F9D6B #D7F0E4 #F5FBF8`; Tím `#5B3FB0 #7B5BD6 #E6DEFA #F8F6FE`.

- **G2 màn phiếu nhập kho:** duyệt **bố cục** theo mẫu `g2-mau-de-xuat.html` (scratchpad, 11:07). Mẫu là HTML phác: màu, tiêu đề tô màu chuyển và nút phẳng trong mẫu **không** lấy; code dùng control và token theme sẵn có (nút cam 3D, Xóa đỏ chữ đậm, `ThemeManager`). Tương tự cho mẫu pane Từ xa.

- **Ghi chép ngoài repo** (scratchpad `docs-out/`: brief `fb1412-sua-nho.md`, 3 dòng `hieu-qua-them.md` → `docs/hieu-qua.md`, bằng chứng ĐVT → `docs/specs/danh-muc-don-vi-tinh.md`): chép vào cùng đợt commit+push phần Chiến đang sửa dở.
- **Patch selftest** (worktree `D:\fnb-claude\chk`): chạy lại selftest, không có ca lỗi mới so với mốc `c92e7bf` (2043 đạt/30 lỗi) + build + Test-Rules đạt → **được commit+push** main (fast-forward).
- Worktree đã dọn 14/12 tối (wt, base, 6 agy fb1412-s3…s9); còn `D:\fnb-claude\chk`.
- Hạn mức: 10h dùng tài khoản Claude khác (đã hồi quota), không cần cắt bớt việc.

- **#1 đã làm (patch riêng, chưa áp):** `D:\fnb-claude\patches\theme-ve-lai-mot-luot.patch`, base `67bec37`, chỉ sửa `Theme/ThemeManager.cs` (bỏ qua nếu trùng theme; WM_SETREDRAW tắt vẽ mọi form đang mở, đổi màu xong RedrawWindow một lượt). Build + Test-Rules đạt. Chưa kiểm: selftest có 156 chỗ gọi `ThemeManager.Apply` — áp patch rồi chạy selftest cùng lần với bước 1 để xem ca nào dựa vào việc Apply lại cùng theme.
- **#2 Chiến chốt: chỉ thêm Tím** (giữ Matcha, Xanh Biển như cũ). Đã làm patch riêng `D:\fnb-claude\patches\them-theme-tim.patch` (base `67bec37`): theme "Tím Oải Hương" trong `BuiltInThemes.cs`, hộp chọn theme rộng 1080 để 5 thẻ một hàng, selftest "Có đúng 5 bảng màu". Build + Test-Rules đạt, đã chụp hộp chọn theme (ổn). Chưa chạy selftest (tương phản AA tính tay đạt).

- **#11 đã làm (patch riêng, chưa áp):** `D:\fnb-claude\patches\dang-nhap-giu-hinh-va-len-truoc.patch` (base `67bec37`, sửa `Program.cs`, `StartupSplash.cs`). Bấm Đăng nhập: chụp hình màn đăng nhập, giữ đúng chỗ (TopMost) tới khi khung chính vẽ xong (`StartupSplash.ShowFrozen`, thay cửa sổ chờ giữa màn của S1; chụp lỗi thì rơi về cửa sổ chờ cũ). Màn đăng nhập hiện ra (kể cả sau đăng xuất) thì TopMost→Activate→bỏ TopMost để nằm trên app khác. Build + Test-Rules đạt. **Chưa test tay**: đăng nhập tay, tự đăng nhập, đăng xuất khi có app khác che, hộp hỏi nâng cấp CSDL (cửa sổ chờ phải đóng trước khi hỏi).

- **Danh mục loại phòng (mới 14/12):** Chiến mở lại spec `docs/specs/danh-muc-loai-phong/` (đã duyệt, Q1 chặn xóa khi còn tham chiếu, Q2 quyền Danh mục bàn khu vực). Làm như việc đã duyệt: màn lưới + hộp thoại + gắn Thêm/Tải/Danh mục cho ô loại phòng ở Theo dõi đặt phòng, hộp sửa bàn, báo sửa chữa.

- **Bảng Theo dõi đặt phòng đẹp hơn (14/12):** patch `D:\fnb-claude\patches\lich-dat-phong-mau-nhe.patch` (base `67bec37`, chỉ đổi màu trong `BookingCalendarView.cs`): đầu cột nền nhạt màu chính, chữ ngày đậm, CN đỏ; dòng nhóm loại phòng tô nhạt thay khối xám đậm; dòng tổng bỏ chữ đỏ; cột hôm nay tô nhạt màu phụ. Build + Test-Rules đạt (cảnh báo file cũ dài thêm 1 dòng). Chưa test tay với dữ liệu có loại phòng + đặt phòng (DB thử không có), chưa đổi bảng màu tối.

- **Thanh Thêm/Tải/Danh mục cho ô "Mục đích" (14/12, Chiến yêu cầu):** ô `_purpose` trong `BookingEditDialog` (bảng `DMUCDICHDAT`) chưa có thanh chân vì bản mới chưa có danh mục Mục đích đặt (`anh-xa-combo.md` dòng 28, chờ quyết Q2 của spec `combo-chan-them-tai-danh-muc`). Bản xuất mã app gốc không có `STABLEDESC` cho `DMUCDICHDAT`. Việc lát: xem app gốc quản lý mục đích ở đâu (danh mục chung No1Lib hay không có); nếu chỉ cần màn danh mục đơn giản (Tên, trạng thái) thì viết spec nhỏ gửi Chiến duyệt, rồi gắn `CatalogLinks.BookingPurposes` cho ô này. Nếu không có danh mục thì ít nhất gắn nút Tải. Không đổi cấu trúc CSDL.

- **Pane "Tiền" trong Đặt hàng - Thêm mới còn xấu (14/12, Chiến):** `BookingEditDialog`, chụp bằng `--render-screen <png> preview.bookingedit`. Điểm em thấy trên ảnh chụp:
  - khung GroupBox viền mảnh kiểu cũ, nửa dưới trống;
  - ô tiền nền xám như bị khóa;
  - ô % nhỏ, chữ "%" lơ lửng;
  - Tổng cộng không nổi bật;
  - nút Xóa nằm lửng dưới khung;
  - khoảng trống lớn giữa cột trường bên trái và pane.

  Hướng sửa: pane kiểu thẻ (`PaneHeaderStrip`/Surface như các màn đã theo style V8), nhãn đậm, ô số căn phải cùng cỡ, Tổng cộng chữ lớn đậm màu chính, khung co theo nội dung và kéo sát cột trái. Chỉ đổi giao diện, không đụng công thức tiền. Gửi Chiến ảnh trước/sau.

- **Dòng bảng nền trắng, dòng chọn nhạt hơn (14/12, Chiến):** patch `D:\fnb-claude\patches\bang-dong-trang-chon-nhat.patch` (base `67bec37`). `ThemeApplier.ApplyGrid` dùng 2 hàm mới `GridRowBack(t)` = trắng (`Draw.Lighten(Surface, 1)`, bỏ sọc xen kẽ) và `GridSelectionBack(t)` = `Draw.Lighten(Primary, 0.12)`; 23 chỗ selftest kiểm `SelectionBackColor == x.Primary` đổi sang `GridSelectionBack(x)` (15 file Diagnostics). Build + Test-Rules đạt, đã chụp so trước/sau. Chưa selftest. Các màn tự tô dòng riêng (tồn kho âm, công nợ…) giữ màu riêng như cũ. Chữ trắng trên nền chọn nhạt tương phản khoảng 4:1 (dưới mức AA 4,5 một chút), Chiến muốn nhạt hơn nữa thì phải đổi chữ dòng chọn sang màu tối.

Phần chiều còn dở: patch sửa selftest ở worktree `D:\fnb-claude\chk` (4 ca am-kho/MST/ST4-3 đã sửa, build + Test-Rules đạt); lần chạy selftest cuối bị ngắt, chạy lại rồi xuất patch.
