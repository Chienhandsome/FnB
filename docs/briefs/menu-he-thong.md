# Brief: Menu Hệ thống (spec `docs/specs/menu-he-thong.md`)

Cập nhật 30/11/2026. Code `2257521` trên `main` (agy 2 vòng, base `f7a8f1c`). Issue #69.

## Đã làm
- Bỏ "Công cụ nhà phát triển" khỏi menu Quản trị (và ánh xạ icon).
- Hệ thống ▸ Cơ sở dữ liệu: **Tạo mới** (Save As `*.fdb`, thông báo 3 dòng như app gốc, không tự chuyển CSDL), **Sao lưu** (Save As một file `.gbk`, `FbBackup`), **Phục hồi** (`FbRestore`; đích đã có thì hỏi ghi đè mặc định Không và thay qua file tạm; chặn đích trùng CSDL đang mở). Giữ dòng chữ đỏ như app gốc. Code: `DatabaseBackupRepository` (Data), `DatabaseMaintenanceService` (Services), `BackupDatabaseDialog`, `RestoreDatabaseDialog`, `NewDatabaseAction` (UI).
- Đăng xuất hỏi "Bạn có muốn thoát khỏi hệ thống không?", tiêu đề "Xác nhận", nút mặc định Yes (Thoát vẫn mặc định No). Không thêm Ctrl+Q.
- Selftest 1589 → 1602, 0 lỗi (13 ca "Hệ thống menu §5").
- Claude tự sửa 2 lần: nhãn hộp Phục hồi bị cắt; `Verbose = true` cho FbBackup/FbRestore (false thì `Execute()` trả về ngay, tệp chưa ghi xong).

## Còn lại / chưa kiểm
- Chiến bấm thử trên bản sao DB (xem issue #69).
- Sao lưu tự động để sau (Q3), cần spec riêng khi chốt luật giữ file.
- Chưa thử CSDL lớn; chưa kiểm 125% DPI; ảnh hộp chỉ một theme.
- Chưa kiểm ở app gốc: thông báo khi file không phải `.gbk`; nút Thoát riêng.
