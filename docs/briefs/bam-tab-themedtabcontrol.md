# Không bấm được tab (ThemedTabControl) — 16/12/2026

## Lỗi
Hộp Cấu hình máy in: bấm tab "Phiếu chế biến — theo trạm" không chuyển (Chiến tưởng bị khóa). Phím mũi tên vẫn chuyển được.

## Nguyên nhân
TabControl gốc trả `HTTRANSPARENT` ngoài vùng tab gốc (hẹp hơn tab tự vẽ), nên chuột rơi xuống control cha. Lỗi ở control dùng chung, màn khác dùng nó cũng dính.

## Đã làm
`Kazuko_FnB.UI/Controls/ThemedTabControl.cs`: xử lý `WM_NCHITTEST`, nhận chuột (`HTCLIENT`) trên tab đã vẽ và nút "»". Base `79d4e51`. Chưa commit.

## Đã kiểm
- Build MSBuild ra thư mục tạm, `Test-Rules.ps1` đạt. Không chạy selftest.
- Script PowerShell 32-bit hỏi `WM_NCHITTEST` từng điểm: bản cũ tab 2 nhận 0/50, tab 1 trượt 7 điểm; bản mới đủ cả hai.

## Chưa kiểm / còn lại
- Chưa bấm tay trên app bản mới (F5 lại).
- Tab "theo trạm": đoạn hướng dẫn bị cắt chữ, mép trên tiêu đề lưới bị che. Chưa sửa.
- Trạm chế biến đang trống: tạo trạm ở tab này, gán nhóm ở Danh mục nhóm mặt hàng ▸ Sửa nhóm.
