# Đợt 3: chặn tiền, kho, nợ theo gói

Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 25/12/2026: "Duyệt theo đề xuất", gồm điểm 15–18). Base: `ac4ee8a`. Loại **nặng**. Luật T1–T6 và chốt 1–14 giữ như đã duyệt ở [phan-a-cach-lam.md](phan-a-cach-lam.md) §4 và [index.md](index.md). Tệp này nói sửa ở đâu, theo thứ tự nào, và bốn điểm mới cần chốt.

## 1. Bốn điểm mới (đọc mã mới thấy, chưa chạy thử)

| # | Chuyện gì xảy ra | Đề xuất |
|---|---|---|
| 15 | **Sửa hóa đơn từng thu nợ cũ.** Khách nợ 200,000, bill 50,000, đã trả đủ 250,000. Hạ gói rồi chỉ sửa ghi chú: nếu coi nợ cũ là 0 như T4 thì app báo **trả lại khách 200,000** và khách nợ lại 200,000 | Hóa đơn đã ghi có thu nợ cũ (`NOCU` khác 0) thì khi sửa vẫn tính nợ cũ như trước. Chỉ hóa đơn không thu nợ cũ mới coi là 0 |
| 16 | **Chốt 2 dựa vào "hóa đơn đã có dòng nguyên liệu chưa".** Hóa đơn thời có Kho chỉ bán 1 lon nước thì không có dòng nguyên liệu nào. Sửa thêm ly cà phê sữa: theo chốt 2 sữa sẽ **không bị trừ** | Đang có `KHO` thì xét thêm: hóa đơn cũ vốn không có món pha chế → tính như bình thường. Có món pha chế mà không có dòng nguyên liệu → là hóa đơn thời Cơ bản, không trừ |
| 17 | **Bàn đang mở đã được giảm khuyến mại, gói vừa bị hạ.** Tắt khuyến mại ngay thì chọn lại bàn là giá tăng, trong khi khách đã xem giá | Hóa đơn đang mở đã có khuyến mại thì tính tiếp đến khi thu tiền. Hóa đơn chưa có thì không áp |
| 18 | **Điểm khi không có `TICHDIEM`.** App ghi điểm vào từng hóa đơn, ở cách tính theo tổng doanh số thì điểm tự có từ doanh thu cũ | Vẫn ghi ngầm, không hiện, không cho dùng. Nâng gói thì khách có sẵn điểm |

Ngoài ra, mục "trả món báo bếp" (phần B4) không liên quan gói: **tách ra làm riêng** sau đợt này.

## 2. Cách làm
Lớp mới `Services/Licensing/FeatureRules.cs` (thuần, không đọc CSDL) giữ mọi luật dưới đây; các dịch vụ chỉ gọi vào. Gói đọc **một lần ở đầu thao tác**, để đổi gói giữa chừng không làm nửa hóa đơn theo gói cũ, nửa theo gói mới.

| Bước | Việc | Tệp chính |
|---|---|---|
| 1 | Ép tắt công tắc theo khảo sát §4 ở `SystemConfig.GetBool`; sửa các chỗ đọc thẳng CSDL (mẫu in, nhân viên, ca, menu) | `SystemConfig.cs`, `FeatureMap.cs`, `PrintTemplateRepository.cs`, `EmployeeService.cs`, `ShiftService.cs` |
| 2 | **Kho khi bán (T1, T3).** Không có `KHO`: không kiểm tồn ở 4 nơi gọi món và lúc thu tiền; không ghi dòng nguyên liệu mới. Hàng lon, chai vẫn trừ tồn ngầm. Sửa hóa đơn cũ theo chốt 2 và điểm 16 | `TableService.Helpers.cs`, `TableService.MilkTea.Stock.cs`, `TableService.Promotions.Gifts.cs`, `TableService.Payment.Execute.cs`, `BillAdjustService.Update.cs` |
| 3 | **Nợ (T4).** Không có `CONGNO`: nợ cũ coi là 0 ở thanh toán, hộp thanh toán và tạm tính; không cho ghi nợ mới. Sửa hóa đơn đang nợ: lưu được nếu số nợ không tăng. Kèm điểm 15 | `TableService.Payment*.cs`, `BillAdjustService*.cs`, `ServicePrintRepository.cs` (nhận tham số) |
| 4 | **Khuyến mại (T5)** kèm điểm 17 | `TableService.Promotions.cs` |
| 5 | **Voucher, thẻ, điểm (chốt 4).** Kiểm ở lớp dịch vụ, không chỉ ẩn ô. Voucher phải chọn từ danh sách đã phát. Thẻ dùng nốt số dư. Điểm không dùng được ở hóa đơn mới; hóa đơn cũ đã dùng điểm thì sửa được, không tăng | `TableService.Payment.Execute.cs`, `BillAdjustService.Update.cs`, `PaymentDialog*`, `TouchPaymentDialog*` |
| 6 | **Chặn tạo mới** cạnh chỗ kiểm khóa có sẵn: nhập, xuất, chuyển, kiểm kê, tồn đầu; thu nợ, trả nợ, nợ đầu; lương, tạm ứng; phát voucher, nạp thẻ; đợt khuyến mại; xuất HĐĐT. Có `KHO` mà không có `CONGNO`: phiếu nhập mới phải trả đủ (chốt 5) | Các `*Service` tương ứng |
| 7 | **Xuất lại định lượng (T2).** Xem trước báo số hóa đơn chưa từng trừ nguyên liệu; mặc định không đụng tới | `MaterialRegenService.cs`, `MaterialRegenDialog` |
| 8 | **Trạm bếp (T6).** Không có `BEP`: mọi trạm coi là in giấy; trạm chưa có máy in thì in ra máy in quầy, báo một lần. Cấu hình trạm trong dữ liệu không đổi | `KitchenPrintRules.cs`, `KitchenPrintCoordinator.*` |
| 9 | **Ẩn phần con còn sót** ở Mặt hàng, Khách hàng, Phiếu thu chi, Thanh toán, trạm bếp theo khảo sát §1. Câu trên điện thoại "Ghi nợ chỉ làm tại quầy" đổi thành "Khách phải trả đủ" | Các hộp tương ứng, `RemoteOrderRouter.Payment.cs` |
| 10 | Nâng lên có `KHO`: nhắc một lần "Nên kiểm kê trước khi dùng số tồn" | `MainForm.Features.cs` |

Không đổi: hủy hóa đơn, xem hóa đơn cũ, xuất dữ liệu, cấu trúc `DATA.FDB`. Key đủ chức năng (mọi khách hiện nay) phải ra **đúng từng đồng, từng dòng kho như trước**.

`KitchenPrintCoordinator.cs` (499 dòng), `StockTakeService.cs` (495), `TableService.Lines.cs` (475) sát 500: phần thêm để ở tệp partial.

## 3. Kiểm
Trên bản chép CSDL, key thử tự ký, gọi thẳng lớp dịch vụ rồi đọc lại CSDL. Không selftest nếu Chiến chưa đồng ý.

- G4, G7–G13 của spec, và phần tiền của G14.
- **G18.** Điểm 15: sửa ghi chú hóa đơn 250,000 ở gói Cơ bản → không trả lại tiền, công nợ khách vẫn 0.
- **G19.** Điểm 16: hóa đơn 1 lon nước ở Chuyên nghiệp, sửa thêm cà phê sữa → trừ đúng 30 ml.
- **G20.** Điểm 17: bàn đang mở giảm 10%, hạ gói, thu tiền → vẫn giảm 10%. Bàn mở sau đó không giảm.
- **G21.** Hóa đơn nợ 50,000, hạ gói: sửa ghi chú lưu được; sửa cho nợ tăng thì bị chặn; hủy được, nợ giảm 50,000.
- **G22.** Gọi thẳng lớp dịch vụ khi thiếu gói (nhập kho, nạp thẻ, phát voucher, thu nợ): đều bị từ chối, CSDL không đổi.
- **G23.** So trước và sau: cùng một chuỗi bán, thu, sửa, hủy ở key đủ chức năng, chạy bằng bản `ac4ee8a` và bản mới, dữ liệu ghi ra giống hệt (trừ mã và giờ).
- **G24.** Chạy lại G23 với bản Trà Sữa, có topping.

Đề xuất chạy selftest **một lần** trước khi lên main, vì đợt này chạm vào thanh toán. Mốc so: 2526 đạt, 41 lỗi có sẵn ở bản FnB.

## 4. Rủi ro
- Bước 2 và 3 là chỗ dễ sai tiền nhất: commit riêng từng bước để lùi được từng phần.
- Hạ gói rồi nâng lại: hóa đơn trong thời gian ở Cơ bản không trừ nguyên liệu, nên tồn nguyên liệu cao hơn thực tế. Đã chấp nhận ở chốt 3; bước 10 nhắc kiểm kê.
- **Có gói thiếu `KHO` mà quán vẫn bán hàng lon, chai:** tồn chạy âm ngầm. Không hiện ra đâu ở gói đó.

## 5. Làm khác kế hoạch (25/12/2026, chờ Chiến xem)
- **Xuất lại định lượng:** hộp vốn không có bước xem trước, nên số hóa đơn bỏ qua báo **sau khi chạy**, kèm ô tích để chạy lại cho cả các hóa đơn đó.
- **Phiếu thu, chi thường gắn khách hoặc nhà cung cấp khi không có `CONGNO`:** kế hoạch chưa nói. Đang làm: tiền vào quỹ, công nợ không đổi.
- **Trạm bếp chưa chọn máy in:** "máy in quầy" là máy in mặc định của Windows trên máy gửi bếp.
- Gộp 9 bước thành 2 commit (lõi tiền, kho, nợ; phần chặn và ẩn) vì nhiều bước sửa chung một tệp.
