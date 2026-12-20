# Nghiệm thu, kế hoạch, rủi ro

## Acceptance criteria

- [ ] **A1.** Đo cùng máy, cùng CSDL, 18 màn của bản thử: không màn nào chậm hơn trước; Sử dụng dịch vụ, Quản lý bán hàng, Danh mục mặt hàng giảm ít nhất 30% ở cả quay lại tab và mở mới.
- [ ] **A2.** Hai báo cáo ngày và kết quả kinh doanh: quay lại tab, số liệu không đổi, dưới 120 ms.
- [ ] **A3.** 18 màn: dữ liệu trên lưới, ô chọn và nhãn tổng giống hệt bản trước trên cùng bản chép CSDL.
- [ ] **A4.** Sửa dữ liệu bằng kết nối khác rồi quay lại tab: thấy số mới, ở màn danh mục, màn bán hàng và cả hai báo cáo.
- [ ] **A5.** Đổi riêng từng thứ ở B2 (số liệu, tham số, mẫu, logo): báo cáo được dựng lại. F5 luôn dựng lại.
- [ ] **A6.** Giả lỗi đọc giữa chừng: báo lỗi như cũ, lần chuyển tab sau nạp bình thường.
- [ ] **A7.** Sau khi chuyển tab xong không còn kết nối nào bị giữ.
- [ ] **A8.** Menu chuột phải ở các màn có menu: đủ mục, đúng kích thước, bo góc, dấu chọn, phím tắt; phím tắt chạy cả khi chưa mở menu lần nào.
- [ ] **A9.** Nghiệm thu bước 1 vẫn đạt: không lộ khung vẽ dở.
- [ ] **A10.** Build đạt, `Test-Rules.ps1` ĐẠT. Selftest chỉ chạy khi Chiến đồng ý.

## Kế hoạch

Không có migration. Làm theo thứ tự, đo lại sau mỗi bước.

1. `Kazuko_FnB.Data/ReadScope.cs` (mới), `DbHelper.Read`, `FormRepository.TableNameOf`.
2. Bật ở `ScreenFactory.CreateView` và `MainForm.Reload.cs`.
3. `Controls/ThemedContextMenu.cs`.
4. `Printing/EmbeddedReportPreviewController.cs` và ba màn gọi nó, phân biệt "quay lại tab" với "bấm nạp".
5. Kiểm A1 đến A10, ghi brief.

## Rủi ro

| Rủi ro | Xử lý |
|---|---|
| Kết nối chung đọc phải số cũ | Không mở transaction dài, mỗi câu đọc có transaction riêng như hiện nay; kiểm ở A4 |
| Hộp lỗi hiện giữa lúc nạp, hẹn giờ của màn khác chạy xen vào | C4: lượt xen vào lúc đang đọc mở kết nối riêng |
| So thiếu một yếu tố làm báo cáo đứng ở số cũ | B2 so toàn bộ dữ liệu và mẫu, B3 cho người dùng ép dựng lại; kiểm ở A5 |
| Hoãn bố cục làm menu sai kích thước lần mở đầu | Bản thử mới đo tốc độ, **chưa xem hình menu**; kiểm ở A8 |
| Máy yếu, CSDL lớn | Chưa đo; số trên chỉ của máy Chiến và CSDL dev |
