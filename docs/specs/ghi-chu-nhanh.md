# Spec: Ghi chú nhanh (nút Ghi chú trên thanh nút nhanh)

- Trạng thái: **ĐÃ DUYỆT** (Chiến, 02/12/2026; đã chốt 6 câu hỏi ở §5). Loại: nhẹ (chỉ ghi bảng ghi chú cá nhân, không đụng tiền, kho, công nợ).
- Nguồn: ảnh Chiến chụp cửa sổ "Ghi chú nhanh" của app gốc (02/12); bảng `SQUICKNOTE` trong DATA.FDB (cấu trúc + một dòng do app gốc tự tạo khi mở); chuỗi SQL và nhãn đọc từ `No1Lib.Sys.DLL` của app gốc (bản chép ngoài repo).

## 1. Hiện trạng bản mới
Nút **Ghi chú** ở thanh nút nhanh (`tb.note`, `MainMenuBuilder`) mở một tab giữ chỗ ("Chức năng này sẽ được bổ sung ở các bước sau"). Chưa có bảng nào được app mới đọc ghi cho chức năng này.

## 2. Hành vi app gốc (đã biết)
- Bấm nút mở cửa sổ riêng **"Ghi chú nhanh"** (không phải tab): tiêu đề "Ghi chú nhanh", ô soạn văn bản có định dạng chiếm gần hết cửa sổ, thanh công cụ ở trên.
- Thanh công cụ (từ trái sang): **Xóa** (dấu X đỏ), mũi tên **trước** (xám khi ở ghi chú đầu), nhãn **"i/N"** (ví dụ 1/1), mũi tên **sau** (xanh), phông chữ (mặc định Segoe UI), cỡ chữ (mặc định 9), **Đậm, Nghiêng, Gạch chân, Gạch ngang**, **căn trái, giữa, phải**, **gạch đầu dòng**, **giảm thụt lề, tăng thụt lề**, **chèn giờ** (biểu tượng đồng hồ), **chèn đường kẻ ngang** (dấu gạch).
- Mỗi người dùng có tập ghi chú riêng: câu đọc là `SELECT ID, NOTEDATA, TIMECREATED FROM SQUICKNOTE WHERE USERCREATEDID = <người dùng> ORDER BY TIMECREATED`; số "N" là `COUNT(*)` cùng điều kiện; ghi chú thứ i là phần tử thứ i theo `TIMECREATED` **tăng dần** (cũ nhất đứng trước).
- **Xóa**: hỏi "Bạn có chắc muốn xóa ghi chú không?"; Có thì `DELETE FROM SQUICKNOTE WHERE ID = <id>` (xóa hẳn, không đặt `STATUS`).
- **Chèn giờ** (Chiến chốt 02/12): chèn **"<tên người dùng> <ngày giờ> viết: "**, ngày giờ theo `dd/MM/yyyy hh:mm tt` (12 giờ, theo văn hóa máy: SA/CH), ví dụ "Admin 02/12/2026 11:20 CH viết: ", con trỏ nằm sau dấu cách cuối.
- Mở lần đầu khi người dùng chưa có ghi chú nào thì app gốc tự tạo một ghi chú rỗng (thấy "1/1"); ghi chú rỗng cũng có dòng trong bảng (RTF rỗng, `STATUS = 30`).

## 3. Dữ liệu (không đổi cấu trúc)
Bảng `SQUICKNOTE`: `ID` (GUID dạng chữ), `STATUS` (30 = đang dùng), `USERCREATEDID`, `USERMODIFIEDID`, `TIMECREATED`, `TIMEMODIFIED`, `SORTORDER` (không dùng, để trống), `NOTEDATA` (BLOB chứa **RTF** dạng byte, ví dụ `{\rtf1\ansi\ansicpg1252\deff0\deflang1033{\fonttbl{\f0\fnil\fcharset0 Segoe UI;}}\viewkind4\uc1\pard\li225\f0\fs18\par}`; phông Segoe UI cỡ 9 = `\fs18`). Bản mới đọc và ghi **cùng định dạng RTF** để hai app dùng chung DATA.FDB đọc được ghi chú của nhau.

## 4. Đề xuất bản mới
- Nút **Ghi chú** mở **hộp thoại "GHI CHÚ NHANH"** (kiểu `ThemedDialog`, không còn tab giữ chỗ), khung theo theme; vùng soạn dùng `RichTextBox` (đọc và ghi RTF); thanh công cụ dùng nút theo style chung (đã chốt: nút cam 3D) và biểu tượng từ bộ icon sẵn có; chữ không cắt ở hai theme Cam Nắng và Xanh Biển, high-DPI, cảm ứng.
- Repository chỉ ở lớp Data (`QuickNoteRepository`: đếm, đọc ghi chú thứ i của người dùng, tạo, cập nhật nội dung, xóa); SQL tham số hóa; View không có SQL; mỗi file `.cs` mới tối đa 500 dòng.
- Người dùng lấy từ phiên đăng nhập (`USERCREATEDID` = ID tài khoản). Ghi dùng `DbHelper` giống các màn khác; `TIMECREATED` lúc tạo, `TIMEMODIFIED` và `USERMODIFIEDID` lúc sửa.
- **Lưu** (Q2): khi bấm mũi tên chuyển ghi chú và khi đóng hộp, **không hỏi**; chỉ ghi khi nội dung hoặc định dạng đã đổi.
- **Ghi chú mới** (Q1): đứng ở ghi chú cuối, bấm mũi tên "sau" thì tạo ghi chú mới (i/N tăng thêm 1) và chuyển tới nó; chỉ tạo khi ghi chú cuối không rỗng (ghi chú rỗng thì mũi tên "sau" vô hiệu).
- **Chèn giờ** (Q3): theo §2, tên người dùng lấy từ tên đăng nhập của phiên. **Chèn đường kẻ ngang**: thêm một dòng kẻ ngang (dãy gạch) tại con trỏ.
- **Modal** (Q5): hộp khóa màn chính khi mở, đóng xong mới thao tác tiếp.
- Selftest không mở hộp thật (dùng `Msg` im lặng và hàm kiểm thử).

## 5. Quyết định của Chiến (02/12/2026)
| # | Câu hỏi | Quyết định |
|---|---|---|
| Q1 | Tạo ghi chú mới bằng cách nào | Bấm mũi tên "sau" ở ghi chú cuối |
| Q2 | Lưu lúc nào, đóng có hỏi không | Lưu khi chuyển ghi chú và khi đóng, không hỏi |
| Q3 | Nút chèn giờ chèn gì | Tên người dùng + ngày giờ + " viết: " |
| Q4 | Có thấy ghi chú người khác không | Chỉ thấy của mình (kể cả Admin) |
| Q5 | Modal hay song song | Khóa màn chính (modal) |
| Q6 | Ghi chú rỗng | Giữ lại, vẫn tính vào "i/N" |

## 6. Tiêu chí selftest (đề xuất)
1. Người dùng chưa có ghi chú: mở hộp tạo đúng một ghi chú rỗng, hiện "1/1"; mở lại không tạo thêm.
2. Gõ chữ có định dạng (đậm, gạch đầu dòng), lưu rồi đọc lại: RTF khớp (cùng văn bản và định dạng đã chọn); ghi chú của người dùng khác không lẫn.
3. Chuyển giữa các ghi chú theo `TIMECREATED` tăng dần; nhãn "i/N" đúng; mũi tên "trước" vô hiệu ở ghi chú đầu; mũi tên "sau" ở ghi chú cuối tạo ghi chú mới khi ghi chú cuối không rỗng và vô hiệu khi rỗng (Q1); chuyển ghi chú và đóng hộp đều lưu mà không hỏi (Q2).
4. Xóa hỏi xác nhận; Có xóa đúng một dòng (DB giảm 1), Không giữ nguyên; xóa ghi chú cuối chuyển về ghi chú còn lại gần nhất.
5. Chèn giờ thêm đúng "<tên người dùng> <dd/MM/yyyy hh:mm tt> viết: " tại con trỏ (Q3); chèn đường kẻ thêm đúng dòng kẻ; người dùng khác không thấy ghi chú này (Q4); ghi chú rỗng được giữ, vẫn tính vào "i/N" (Q6).
6. Đọc ghi chú do app gốc tạo (RTF mẫu ở §3) hiển thị đúng; RTF bản mới ghi ra app gốc mở được (kiểm bằng cách nạp lại bằng `RichTextBox`).
7. Không có thao tác ghi nào ngoài `SQUICKNOTE`; selftest toàn bộ không thêm ca lỗi; ảnh hộp ở hai theme.

## 7. Không làm
Chia sẻ hoặc đồng bộ ghi chú giữa máy/người dùng, tìm kiếm ghi chú, đính kèm hình, nhắc lịch, bản máy tính bảng.
