# Brief: logo công ty trên báo cáo và mẫu in

Spec: [`docs/specs/logo-bao-cao.md`](../specs/logo-bao-cao.md) (Chiến duyệt 15/12). Nguồn: `temp/fix.md` dòng 79.

## Đã làm (15/12, Claude, chưa commit)
- `Printing/ReportLogo.cs` (mới): đọc `SCONFIG` `Logo` theo DB của phiên, gắn vào ô ảnh `ptLogo` nếu mẫu có; không ảnh, không ô, ảnh hỏng thì bỏ qua (như `No1Lib.Sys` `ReportProcessor` của gốc, đã dịch ngược đối chiếu).
- `FastReportEngine.TryPrepare`: gọi `ReportLogo.Apply(report)` trước `Prepare()`; `LoadTemplateIntoReport` đổi sang `internal` cho selftest.
- Áp cho cả mẫu báo cáo (37/156 có `ptLogo`) và mẫu phiếu (26/67), như gốc.
- Selftest mới `SelfTest.ReportLogo.cs` (2 ca, mẫu "BAO CAO HANG TON KHO"): có logo / bỏ logo / ảnh hỏng / mẫu không có ô / đổi logo dựng lại thấy ảnh mới. Ca tự trả lại `Logo` cũ của DB thử.

## Kiểm
- Build đạt, Test-Rules đạt (cảnh báo `SelfTest.cs` dài thêm 1 dòng đăng ký ca).

## Chưa kiểm
- Chưa chạy selftest (chờ Chiến đồng ý).
- Chưa xem bằng mắt trên app thật (in/xem báo cáo có logo).
