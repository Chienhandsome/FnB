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

Cả 18 màn đều nhanh hơn. **A1 chưa đạt một chỗ:** quay lại Sử dụng dịch vụ giảm 25%, spec đòi 30%. Phần còn lại là dựng ô bàn và đổ ô khách hàng, ngoài ba cách đã duyệt.

## Đã kiểm (script trên bản chép CSDL, so với bản `a31f3cf`)
- A2 đạt. A3: 125 màn và báo cáo, 1.125 bản chụp nội dung giống hệt. A4: sửa số liệu bằng kết nối khác, quay lại thấy số mới.
- A5: đổi số liệu, mẫu, logo hoặc bấm nạp đều dựng lại. Chưa thử riêng việc đổi tham số. A6 (lỗi giả ở tầng đọc), A7 đạt.
- A8: 122 menu giống hệt về vị trí, mục, phím tắt, hình. A9: như bước 1 (chỉ Từ xa lộ khung, có từ trước).
- A10: build, `Test-Rules` đạt. Không chạy selftest.

## Chưa kiểm
- Bấm tay, máy yếu, CSDL lớn, 125%, tài khoản không phải Admin, menu con và bản cảm ứng.
- Báo cáo SQL: nội dung đã so, nhưng chưa đo tốc độ và chưa đếm số lần dựng lại.
