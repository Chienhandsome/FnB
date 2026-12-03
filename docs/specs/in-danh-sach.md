# In danh sách, đợt 1: thành phần dùng chung và Danh mục mặt hàng

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt phần C của `in-dot-2.md` ngày 02/12/2026). Đợt 1 đã làm: `fb55ffd`. Đợt 2 đã làm: `2199222`.
- Yêu cầu: [`in-dot-2.md`](in-dot-2.md) §4.2 và §4.3. File này chỉ thêm phạm vi đợt 1 và kết quả thử kỹ thuật; không đổi yêu cầu.

## Phạm vi đợt 1
- Hộp "Cấu hình trang in" và bộ dựng bảng dùng chung, nhận một lưới bất kỳ.
- Nối vào Danh mục mặt hàng: mục chuột phải "In danh sách" của lưới mặt hàng (và nút In trên thanh công cụ màn đó nếu có).
- Các chỗ "In danh sách" khác giữ nguyên "chưa hỗ trợ" (đợt 2).

## Kết quả thử FastReport (03/12, `FastReport.DLL` trong `lib`, trên 3 mẫu lấy từ bản copy CSDL)
Chèn `DataBand` có `DataHeaderBand` (`RepeatOnEveryPage`) và các `TextObject` vào XML mẫu, ngay trước `ReportSummaryBand`: cả ba mẫu dựng được với 80 dòng, tiêu đề cột lặp mỗi trang, qua `FastReportEngine.TryPrepare`.
- Mẫu: `STEMPLATE` tên `Mẫu 80`, `Mẫu A4 nằm ngang`, `Mẫu A4 thẳng đứng`, `SFORMID` trống. Có sẵn nguồn `Table0` (`ReferenceName="Data.Table0"`), không có băng dữ liệu.
- Biểu thức ô là `[Table0.TÊNCỘT]` (không phải `[Data.Table0.…]`).
- Hai chữ giữ chỗ `[TIÊU ĐỀ BÁO CÁO]` và `[Tham số báo cáo]` phải được thay trước khi Prepare, nếu không script mẫu lỗi biên dịch. Chữ người dùng gõ (tiêu đề, ghi chú, tên cột) không được để FastReport hiểu `[...]` là biểu thức.
- Mẫu cần tham số `CompanyName`, `CompanyAddress`, `CompanyPhone`, `CompanyEmail`: lấy như các bản in khác đang làm.
- Bề rộng bảng bằng bề rộng `ReportTitleBand` của mẫu.
