# Cột trái tab Báo cáo: gộp một cây (16/12/2026)

Chiến chọn phương án B trong 3 ảnh đề xuất. Không giao agy. Base `385a712`. Chưa commit.

## Đã làm
- `ReportBrowser/ReportTreeView.cs` (cây tự vẽ), `ReportDisplayName.cs` (tên chữ thường); bỏ SplitContainer và lưới danh sách.
- Spec `specs/tab-bao-cao/nghiep-vu.md` §2.

## Đã kiểm
- Build Debug, `Test-Rules.ps1`.
- Ảnh trên bản chép DB; gửi thông điệp chuột giả: xổ/thu nhóm không đổi báo cáo, bấm báo cáo đổi tham số.

## Chưa kiểm
- Chưa chạy selftest, chưa bấm tay (bàn phím, nháy đúp mở tab, cảm ứng, đổi bảng màu).
