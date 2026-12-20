# Nghiệm thu: thư mục data mặc định

## Acceptance criteria

- [ ] AC1. Máy sạch (không `settings`, không `Database\DATA.fdb`): mở tab "Cơ sở dữ liệu" thấy sẵn `...\ProgramData\KAZUKO FnB\Data\DATA.FDB`.
- [ ] AC2. Bấm "Tạo dữ liệu mới" không đổi đường dẫn: thư mục tự tạo, `DATA.FDB` mở được, số bảng bằng `TEMPLATE.FDB`, đăng nhập admin mật khẩu trống như trước.
- [ ] AC3. Dùng đủ các tính năng sinh file phụ: `DATA_HDDT.FDB`, `DATA_TRAM.FDB`, `DATA_APPFOOD.FDB` đều nằm cùng thư mục với `DATA.FDB`; không có file `.FDB` nào ở Desktop hay thư mục cài.
- [ ] AC4. Sao lưu tự động với `DuongDanSaoLuu` rỗng ghi `bak_MM_dd_yyyy.gbk` vào `...\Data\Backup\`; dọn đúng quy tắc 29 bản.
- [ ] AC5. Máy đã lưu `DatabasePath` ở Desktop: mở app dùng đúng file đó, không hỏi gì, không file nào bị tạo hoặc chép sang thư mục mặc định.
- [ ] AC6. Máy đã đặt `DuongDanSaoLuu` riêng: sao lưu vẫn vào đó.
- [ ] AC7. Người dùng chọn nơi khác ở tab CSDL: dùng nơi đó; file phụ cạnh nó.
- [ ] AC8. Tài khoản Windows B (cùng máy) mở app: ghi được `DATA.FDB` do tài khoản A tạo. Không cấp được quyền: có thông báo một dòng, app vẫn chạy với tài khoản tạo.
- [ ] AC9. Không ghi được `ProgramData`: báo lỗi rõ, cho chọn nơi khác; không tự đổi chỗ.
- [ ] AC10. Chế độ máy chủ Firebird: không đổi hành vi.
- [ ] AC11. Gỡ cài đặt giữ `ProgramData\KAZUKO FnB\Data` và file trong đó. `Test-Installer.ps1` chạy với `-Allow` đường dẫn này vẫn ĐẠT.
- [ ] AC12. Build ĐẠT, `tools/check/Test-Rules.ps1` ĐẠT. Không tự chạy selftest (hỏi Chiến trước, theo CLAUDE.md).

## Kế hoạch implement

1. `Infrastructure`: thêm `AppPaths.DefaultDataDirectory` (một chỗ định nghĩa) và dùng làm bước cuối của `AppSettings.DefaultDatabasePath()` (sau cấu hình `DatabasePath` và sau tìm `Database\DATA.fdb`).
2. `Services/DatabaseService` (tạo mới từ `TEMPLATE.FDB`): mở hộp ở thư mục mặc định; hàm `EnsureDataDirectory()` tạo thư mục và cấp quyền theo [nghiep-vu.md](nghiep-vu.md).
3. `Services/AutoBackupService.ResolveBackupDirectory`: thư mục mặc định thành `DefaultDataDirectory\Backup`; cập nhật chú thích và [sao-luu-tu-dong.md](../sao-luu-tu-dong.md).
4. UI tab "Cơ sở dữ liệu": hiển thị gợi ý đường dẫn mặc định, báo lỗi theo AC8/AC9. Không SQL trong View; màu và cỡ chữ theo token như hiện có.
5. Kiểm: build, `Test-Rules.ps1`, thử tay AC1 đến AC9 trên máy sạch (xóa `settings`); chạy `Test-Installer.ps1` cho AC11.
6. Ghi `docs/briefs/thu-muc-data-mac-dinh.md`, thêm dòng `docs/hieu-qua.md`.

Dự kiến chạm khoảng 4 đến 5 file `.cs`, không đổi schema. Chưa xác minh trong code: chỗ hộp "Tạo dữ liệu mới" lấy thư mục mở sẵn; đọc ở bước 2 trước khi sửa.

## Rủi ro / câu hỏi mở

- Cấp quyền `Users` Modify trên `ProgramData` là quyết định bảo mật (mọi tài khoản Windows đọc/ghi được dữ liệu bán hàng). Máy quầy thường dùng chung một tài khoản nên chấp nhận; nếu Chiến muốn riêng tư theo tài khoản thì đổi sang `%LOCALAPPDATA%`.
- Máy khách đã có sao lưu ở thư mục app cũ sẽ không thấy chúng ở chỗ mới (xem phần Sao lưu); chỉ ảnh hưởng chỗ tìm file, không mất.
- Thư mục `SAOLUU_TR...` thấy trên Desktop máy khách chưa rõ do phần nào tạo (không có trong code). Spec này không đụng tới nó; nếu do tính năng khác tạo thì cần tra riêng.
