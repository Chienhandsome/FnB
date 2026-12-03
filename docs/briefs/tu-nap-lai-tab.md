# Tự nạp lại dữ liệu khi quay lại tab

Spec: docs/specs/tu-nap-lai-tab.md (duyệt 03/12/2026). Base `7d367e6`.

## Đã làm
- `MainForm.Reload.cs`: quay lại tab thì gọi `IReloadOnActivate`; lần mở đầu không nạp.
- `Reload/`: phần nạp lại của từng màn; `ViewState.cs` giữ dòng chọn, sắp xếp, vị trí cuộn, mục trong ô chọn.
- Thêm `partial` cho 10 lớp màn.

## Đã kiểm
- MSBuild x86 đạt.
- Gọi thử nạp lại 11 màn bằng script, không ném lỗi; lưới không có dòng nên chưa chứng minh được gì thêm. Chiến bảo dừng.

## Chưa kiểm
- Các màn còn lại; giữ dòng chọn/bộ lọc; bấm thử trong app; selftest (không chạy, Chiến dặn).

## Khác spec
- Đọc lỗi: màn vẫn xử lý như cũ (xóa lưới, hiện lỗi), không giữ dữ liệu đang hiện.
- Báo cáo SQL/mẫu chạy lại theo tham số đang hiển thị trên màn, không phải tham số lần Xem trước.
