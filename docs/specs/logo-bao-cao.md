# Logo công ty trên báo cáo và mẫu in

Nguồn: `temp/fix.md` dòng 79 ("các báo cáo chưa hiện logo công ty"). Trạng thái: Chiến duyệt 15/12.

## Hiện trạng

- Logo đặt ở Cấu hình toàn hệ thống, lưu ở `SCONFIG` dòng `NAME = 'Logo'`, cột `BLOBVALUE`. Hộp Cấu hình đã chọn/bỏ ảnh được.
- 37/156 mẫu báo cáo (`SREPORTTEMPLATE`: tồn kho, công nợ, biểu đồ doanh thu, mẫu A4…) và 26/67 mẫu phiếu (`STEMPLATE`) có ô ảnh tên `ptLogo`. Ô này không có nguồn ảnh trong mẫu.
- App gốc gắn ảnh lúc chạy (`No1Lib.Sys`, `ReportProcessor`, gọi ở cả 3 đường: in phiếu, chạy báo cáo, in từ màn hình):
  đọc `SCONFIG` `Logo`; có ảnh (khác NULL, dài > 0) thì tìm đối tượng `ptLogo` trong báo cáo, nếu là ô ảnh thì gán ảnh; lỗi thì bỏ qua, vẫn in.
- Bản viết lại chưa làm bước này: mọi mẫu có `ptLogo` in ra ô trống.

## Làm

- Một chỗ duy nhất: `Printing/FastReportEngine.TryPrepare`, sau khi nạp mẫu, trước `Prepare()`. Mọi đường in/xem/xuất Excel/PDF đều đi qua đây.
- Đọc ảnh qua `ConfigRepository.LoadBlob("Logo")` với DB của phiên (`AppSession.DatabasePath`). Không có phiên hoặc không có ảnh: bỏ qua.
- Tìm `ptLogo` (`report.FindObject`); là `PictureObject` thì gán ảnh từ bytes. Không có ô, không phải ô ảnh, ảnh hỏng: bỏ qua, không báo lỗi, vẫn in (như gốc).
- Không đổi mẫu, không đổi kích thước/vị trí ô, không đổi DB.
- Code ở file mới `Printing/ReportLogo.cs` (dưới 100 dòng), `FastReportEngine` chỉ thêm một dòng gọi.

## Nghiệm thu

1. Có logo trong Cấu hình: in/xem một báo cáo có `ptLogo` (vd. Báo cáo hàng tồn kho) thấy logo ở góc trên trái.
2. Bỏ logo trong Cấu hình: báo cáo vẫn in bình thường, ô logo trống, không có thông báo lỗi.
3. Mẫu không có `ptLogo`: in như cũ. Mẫu phiếu có `ptLogo` cũng được gắn logo (như gốc).
4. Đổi logo rồi in lại (không cần khởi động lại app): thấy logo mới.
5. Build đạt, `Test-Rules` đạt. Selftest: thêm 1 ca kiểm 1 và 2 trên một mẫu có `ptLogo` (chạy khi Chiến đồng ý).
