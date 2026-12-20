# Spec: Sao lưu tự động khi đăng nhập

- Trạng thái: **ĐÃ DUYỆT** (Claude tự duyệt 04/12/2026, chế độ vắng mặt theo yêu cầu của Chiến đêm 03/12)

Quyết định của Chiến 03/12: chạy lúc mở app (đăng nhập) khi đến hạn, theo cấu hình có sẵn, dùng lại cách sao lưu tay.

## Đối chiếu app gốc (đọc mã đã dịch ngược, khung chính + hộp "TỰ ĐỘNG SAO LƯU DỮ LIỆU")

- Chỉ chạy khi `TuDongSaoLuuDuLieu` = 30 và CSDL là máy này (embedded/localhost).
- `SoNgaySaoLuu` ép về 0..30; 0 thì không chạy.
- Thư mục: `DuongDanSaoLuu` (thêm `\` cuối nếu thiếu); rỗng thì `<thư mục app>\Data\Backup\` (đã đổi: mặc định mới `%ProgramData%\KAZUKO FnB\Data\Backup\`, xem [thu-muc-data-mac-dinh](thu-muc-data-mac-dinh/index.md)).
- Đến hạn: không tồn tại tệp `bak_MM_dd_yyyy.gbk` nào cho N ngày gần nhất (hôm nay, hôm qua, ... hôm nay-(N-1)) trong thư mục đó.
- Tệp tạo ra: `bak_MM_dd_yyyy.gbk` (ngày hôm nay).
- Chạy nền, không chặn người dùng; báo bằng thông báo góc màn hình; lỗi chỉ báo, không chặn.
- Dọn tệp cũ: gốc xóa các `*.gbk` cũ nhất trong thư mục mặc định, giữ lại 29 tệp mới nhất. Gốc không dùng `SoFileSaoLuu` ở đây.

## Làm

1. `Services/AutoBackupService` (mới): phần quyết định thuần (cấu hình + danh sách tệp + ngày hôm nay → có đến hạn không, đường dẫn đích, danh sách tệp cần dọn) tách khỏi phần ghi tệp để test được. Thêm getter `SoNgaySaoLuu`, `DuongDanSaoLuu` vào `SystemConfig` nếu chưa có.
2. Sao lưu bằng `DatabaseMaintenanceService.Backup` (cách sao lưu tay). Thư mục đích chưa có thì tạo (cả thư mục tự chọn). Ghi ra tệp tạm cùng thư mục, thành công mới đổi tên thành `bak_...gbk`; lỗi thì xóa tệp tạm. Không bao giờ để tệp `.gbk` dở dang mang tên chính thức.
3. Gọi một lần sau mỗi lần đăng nhập thành công (kể cả tự động đăng nhập), khi khung chính đã hiện, chạy trên luồng nền. Không chạy khi `--selftest`, `--render-*`, hoặc MainForm do test dựng (`SkipConfirm`).
4. Thông báo: không dùng MessageBox chặn. Hiện dòng trạng thái ở khung chính (đang sao lưu / đã sao lưu: đường dẫn / lỗi: thông báo ngắn). Đóng app khi đang sao lưu: chờ luồng xong (không cắt ngang giữa chừng).
5. Dọn tệp (TẠM, an toàn hơn gốc): chỉ xóa tệp tên đúng mẫu `bak_dd_dd_dddd.gbk` trong thư mục mặc định `Data\Backup\`, giữ 29 tệp mới nhất theo thời gian ghi; chỉ dọn sau khi bản mới đã tạo thành công. Không xóa gì trong thư mục người dùng tự chọn.

## Nghiệm thu

- A1: `TuDongSaoLuuDuLieu` khác 30, hoặc `SoNgaySaoLuu` <= 0: không tạo tệp, không tạo thư mục.
- A2: đến hạn: tạo đúng một `bak_MM_dd_yyyy.gbk`, khôi phục được; gọi lần hai cùng ngày không tạo thêm.
- A3: N=3: có tệp ngày hôm nay-2 thì chưa đến hạn; chỉ có tệp ngày hôm nay-3 thì đến hạn.
- A4: thư mục tự chọn có/không có `\` cuối đều đúng; đường dẫn sai (ổ không tồn tại) chỉ báo lỗi, app chạy tiếp, không còn tệp tạm.
- A5: dọn: 35 tệp đúng mẫu + 1 tệp `.gbk` tên khác trong thư mục mặc định → còn 29 tệp mẫu mới nhất và tệp tên khác; thư mục tự chọn không bị xóa gì.
