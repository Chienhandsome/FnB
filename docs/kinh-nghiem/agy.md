# Kinh nghiệm: giao việc cho agy

## Quyền, phạm vi, script

- **agy `--sandbox`:** quy tắc chặn phải là đường dẫn tuyệt đối, dạng tương đối làm mọi lệnh shell bị dừng (đã sửa 25/11, `5e5ed90`, đã thử lại: vẫn chặn đọc `POS TAP/`, ghi `docs/`, đọc repo chính). Trong sandbox lệnh `git` báo `not a git repository`. Ký tự `|` nằm trong chuỗi mẫu tìm cũng làm lệnh bị từ chối.
- **Đang chạy agy thì Chiến đừng chạy app hay build ở thư mục chính:** app ghi vào `Kazuko_FnB/Database/DATA.fdb`, bước kiểm phạm vi chặn (đã xảy ra 25/11). Khi bị chặn, so giờ file `bin/obj`, `firebird.log`, tiến trình `devenv` trước khi kết luận, rồi hỏi Chiến.
- **Claude cũng vậy: đang chạy agy thì không chạy `isql` ở `D:\Working\FnB\Firebird_2_5`** (nó ghi `security2.fdb` mỗi lần kết nối, làm kiểm phạm vi chặn; đã xảy ra 26/11). Cần truy vấn thì đợi agy xong. Đã lỡ: đối chiếu giờ sửa file và log agy, hỏi Chiến; không sửa snapshot.
- **File ở thư mục chính bị xóa lúc agy chạy:** xem Thùng rác (`Shell.Application`, `System.Recycle.DateDeleted` ghi giờ UTC) để biết lúc nào, rồi hỏi Chiến. Đã xảy ra 26/11 (Chiến xóa `KAZUKO TEA`). Kiểm lại phạm vi bằng một lượt agy `-Mode plan` cùng hội thoại: lượt đó chụp mốc mới.
- **agy đổi bản thì thử lại quyền bằng file mồi đặt cả trong và ngoài `%TEMP%`.** Bản 1.5.17 (25/11): đọc, ghi được `%TEMP%` dù ngoài workspace (rào chặn khác còn tác dụng); shell đứng ở `agy-in`, không ở worktree; MSBuild chỉ được phép đúng dạng `& '...\MSBuild.exe' <tham số>`.
- **Trước khi dặn agy luật đọc số, thử trên lưới thật:** lưới hiện số kiểu vi-VN (`1.500`) nên dặn "gõ 2.5 không được thành 25" làm `1.600` thành 1,6. Ô `NumericUpDown` thì đọc theo Windows (máy en-US: `2,5` ra 25).
- **`Test-AgyScope.ps1` chặn nhầm "File ngoài Kazuko_FnB/ bị sửa: warning: … LF will be replaced by CRLF":** câu cảnh báo của git bị đọc thành tên file khi agy lưu file bằng LF. 26/11 Chiến cho đổi file đó sang CRLF (`git hash-object` không đổi) rồi chạy lại script với `-Since`, `-BeforeFile`. Hỏi Chiến trước khi làm; script chưa sửa.
- **Đang chạy agy thì mọi việc ghi file trong `D:\Working` đều bị tính là chặn**, kể cả dự án khác (26/11: pull và Unity ở `ZombieCarPrototype`, 1.478 file). Nhắc Chiến trước khi giao việc. Xác định nguyên nhân bằng `git reflog` của dự án đó và hỏi Chiến.
- **Prompt phải cấm hẳn lệnh `git`:** shell của agy không đứng ở repo nên agy thêm `git -C …`, ngoài mẫu được phép, và cả lượt bị dừng.
- **`duration_seconds` và token trong `agy-out.txt` là cộng dồn theo hội thoại.** Cách tính từng lượt ở đầu `hieu-qua.md`.
- **`Publish-AgyFeature.ps1` tự thêm `feat: ` vào `-Title`:** không ghi tiền tố trong tiêu đề (26/11 ra `feat: feat:`, không sửa được lịch sử `main`).
- **Chi tiết ca selftest có xuống dòng thì `Test-AgyBuild.ps1` đọc sai tên ca**, báo "mất ca" dù ca vẫn đạt (26/11). Dặn agy bỏ xuống dòng trong chuỗi chi tiết.
- **Bỏ ca selftest đã đạt (Chiến đồng ý):** bớt đúng các tên đó khỏi `passNames` và giảm `pass` trong `_tmp/<feature>/baseline.json`, giữ bản gốc cạnh đó, liệt kê trên issue. Không sửa script.

## Rút từ 27/11

- **Tên cột schema:** agy hay bịa cột (`CONGNOBANDAU`, `SOLUONG`, `TDONHANGID` trong `TLUUVET`...). Dặn "kiểm tên cột thật trong schema trước khi viết SQL"; `TDONHANGCHITIET` dùng `SLNHAP`/`SLXUAT`.
- **`internal` và `public`:** method Data mà Services/UI gọi qua assembly phải `public`; thiếu thì lỗi biên dịch chỉ lộ khi Claude chạy build (agy không dịch được trong sandbox).
- **Bash bị từ chối:** agy dừng sớm khi gọi Bash. Nối vòng tiếp cùng `-Conversation` với lời nhắn "không chạy lệnh shell nào, chỉ dùng công cụ đọc/ghi file". `-Message` không được chứa dấu ngoặc kép.
- **Chốt chặn phạm vi:** commit docs ở thư mục chính khi agy đang chạy làm hỏng kiểm phạm vi; file ngoài worktree (`.ssh\known_hosts`, dự án khác trong `D:\Working`) báo lỗi chặn nhưng `Publish-AgyFeature` không soi file ngoài; kiểm xem có phải việc khác của Chiến không. CRLF/LF: file mới agy ghi LF làm git cảnh báo "LF will be replaced by CRLF" bị tính là lỗi chặn: đổi file đó sang CRLF (dùng đường dẫn tuyệt đối khi ghi, .NET `File` không theo thư mục hiện tại của PowerShell).
- **Prompt:** chỉ cần trỏ spec và chức năng mẫu vừa xong cộng danh sách bẫy trên thì agy xong một vòng sạch (Xuất/Chuyển kho, Kho hàng).

## Rút từ đêm 27–28/11

- **Danh sách cột thật:** với bảng ít dùng (`TBANGLUONGTONGHOP`, `TBANGLUONGCHITIET`...) đọc cột bằng `isql` (`RDB$RELATION_FIELDS`) rồi **dán nguyên vào prompt vòng 1**; bảo agy "tự tra" thì agy ghi cột `NAME` vào bảng không có cột đó (Tính lương mất thêm 2 vòng).
- **Hết hạn mức (429):** kết quả `status = ERROR`, `response` rỗng, log ghi "Resets in ...". Chờ qua mốc rồi chạy tiếp cùng `-Conversation`; không cần làm lại từ đầu.
- **agy đọc file ngoài worktree bị chặn (`denied: read_file`)**: đừng chỉ đường dẫn `_tmp\...\build-rN.log` trong lời nhắn; dán nguyên văn lỗi vào tin nhắn.
- **Cảnh báo biên dịch mới cũng tính là không đạt** (vd `CS0184`: `c is X` luôn sai khi `X` không phải `Control`); dặn agy tránh từ đầu hoặc Claude tự sửa một dòng.
- **Lọc menu theo cấu hình dùng chung:** vòng 1 Danh mục cửa hàng agy lọc **mọi** menu theo `VISIBLECONFIGID`, làm ẩn Voucher và Khuyến mại trong DB demo. Luôn dặn "chỉ áp cho đúng menu mới, các menu khác giữ nguyên hành vi".
- **Ca selftest gán lên bản ghi dùng để so sánh:** `afterLock.Locked = false` rồi mới `Check(... afterLock.Locked ...)` làm ca đỏ giả. Dặn dùng biến riêng cho từng bước.
- **Hộp thoại 150% DPI ở 1366×768:** dặn làm gọn từ đầu (hai tab, ô tổng một hàng, gộp hàng); sửa sau tốn một vòng.
- **Mẫu cần bám:** nêu đúng tên file mẫu vừa xong (EmployeeEditDialog, `PhieuThuDialog` chế độ tạm ứng/chi lương, Voucher cây nhóm) cùng danh sách bẫy thì agy xong ngay vòng 1 (Chi lương, Tồn nhiều kho, Kiểm soát order).
- **Docs commit giữa lúc worktree đang mở:** nếu chỉ đổi `docs/`, `Publish-AgyFeature` đưa worktree lên base mới và bắt chạy lại `Test-AgyBuild` một lần rồi Publish.

## Rút từ đêm 03→04/12

- **agy không build được** nên lỗi biên dịch lộ dần theo từng project; prompt đòi tra chữ ký hàm thật. agy tự tạo subagent rồi chờ thì lượt kết thúc `ERROR`, không có file nào.
