# Brief: Giảm thời gian nạp khi mở và chuyển tab (bước 2)

- Spec: [`giam-thoi-gian-nap-tab`](../specs/giam-thoi-gian-nap-tab/index.md), Chiến duyệt 20/12/2026. Base `a31f3cf`. Claude viết.

## Đã làm
- `Kazuko_FnB.Data/ReadScope.cs` (mới): các lượt `DbHelper.Read` trong một lần mở hoặc chuyển tab dùng chung một kết nối. Bật ở `ScreenFactory.CreateView` và `MainForm.Reload.cs`. Tên bảng chỉ nhớ trong phạm vi đó.
- `Printing/ReportFingerprint.cs` (mới), `EmbeddedReportPreviewController.ReloadKeepingUnchanged`: quay lại tab báo cáo vẫn đọc CSDL, giống hệt thì giữ trang. Khác spec B4 ở cách làm: so bằng mã SHA-256 tính trước khi đưa cho FastReport, không giữ bản chép bảng.
- `ThemedContextMenu`: bố cục một lần, ở `SetVisibleCore`.

## Kết quả đo (ms, trung vị, hai lượt, máy Chiến, bản Debug, CSDL dev)
| Màn | Quay lại: trước → sau | Mở mới: trước → sau |
|---|---|---|
| Sử dụng dịch vụ | 150 → 112 | 137 → 89 |
| Quản lý bán hàng | 69 → 43 | 99 → 41 |
| Danh mục mặt hàng | 79 → 48 | 347 → 97 |
| Chi tiết hoạt động ngày | 244 → 46 | 259 → 237 |
| Tổng hợp kết quả kinh doanh | 405 → 33 | 422 → 398 |

Cả 18 màn đều nhanh hơn. Bảng trên là của commit `c007af4`.

## Làm tiếp: Sử dụng dịch vụ (base `c007af4`)
- Theo [D1 đến D3](../specs/giam-thoi-gian-nap-tab/su-dung-dich-vu.md): `ServiceOrderRepository.TableStatus.cs`, `TableMapView.Update.cs`, `LookupCombo.SetItemsAndSelect`.
- Đo ba lượt: quay lại tab 111 → 24 ms, mở mới 91 → 61 ms. A1 đạt cả ba màn.
- 33 tình huống (đổi tiền, đặt bàn, sửa chữa, khách, thêm/đổi/xóa bàn và khu vực, đổi màu, nhấp đúp, menu chuột phải, tự làm tươi): nội dung và hình ô bàn giống hệt bản `c007af4`.
- Chưa kiểm: chạy thật bản cảm ứng và đặt món từ xa (dùng chung câu đọc bàn), CSDL nhiều phiếu đặt.

## Làm tiếp: Quản lý bán hàng (base `67dd526`)
- Theo [E1 đến E3](../specs/giam-thoi-gian-nap-tab/quan-ly-ban-hang.md). Quay lại tab: 64 → 41 ms (22 hóa đơn, đang mở một hóa đơn), 128 → 78 ms (308 hóa đơn), 39 → 22 ms (danh sách trống). Mở mới không đổi, khoảng 41 ms.
- Sửa lỗi của `67dd526`: gõ dở vào ô khách rồi quay lại tab Sử dụng dịch vụ thì ô vẫn hiện chữ gõ dở, dù khách của hóa đơn không đổi.
- 58 bản chụp ở hai màn (kể cả Điều chỉnh hóa đơn): nội dung, hình và hóa đơn giống bản trước; chỉ khác chữ của nhãn phủ đang ẩn.
- Chưa kiểm: bấm tay, hóa đơn gộp, tài khoản không xem được giá.

## Đã kiểm (script trên bản chép CSDL, so với bản `a31f3cf`)
- A2 đạt. A3: 125 màn và báo cáo, 1.125 bản chụp nội dung giống hệt. A4: sửa số liệu bằng kết nối khác, quay lại thấy số mới.
- A5: đổi số liệu, mẫu, logo hoặc bấm nạp đều dựng lại. Chưa thử riêng việc đổi tham số. A6 (lỗi giả ở tầng đọc), A7 đạt.
- A8: 122 menu giống hệt về vị trí, mục, phím tắt, hình. A9: như bước 1 (chỉ Từ xa lộ khung, có từ trước).
- A10: build, `Test-Rules` đạt. Không chạy selftest.

## Chưa kiểm
- Bấm tay, máy yếu, CSDL lớn, 125%, tài khoản không phải Admin, menu con và bản cảm ứng.
- Báo cáo SQL: nội dung đã so, nhưng chưa đo tốc độ và chưa đếm số lần dựng lại.
