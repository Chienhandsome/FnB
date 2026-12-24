# Phần A: Cách làm

## 1. Đọc gói từ key
- `KivaroKey.cs`: **chỉ thêm** `Features` và `Allows(part)`, gán `Features` khi tạo kết quả hợp lệ. Không chép đè tệp của GV: bản trong app có ghi tệp an toàn, khóa liên tiến trình, `CanCheck` mà bản mẫu không có.
- Lớp mới `Services/Licensing/FeatureGate.cs`, nơi duy nhất trả lời câu hỏi về gói:
  - `Has("KHO")`: lấy key từ `LicenseGate.Current`. Chưa có key, đang dùng thử hoặc key không có `GOI` → có.
  - Bảng tĩnh: công tắc → phần, mục menu → phần, báo cáo → phần. Mã lạ trong key bỏ qua.
  - Sự kiện `Changed`, chỉ bắn khi danh sách phần thật sự đổi.
- Không cần nhớ thêm 1 phút như GV viết: `LicenseGate` đã nhớ kết quả và đọc lại khi nhận key, dán key, bị khóa hoặc sang ngày.
- Máy con lấy key của máy chủ: chỉ đổi nguồn nạp ở `LicenseGate.Configure`, `FeatureGate` giữ nguyên.
- Thử gói: tự tạo một cặp khóa thử, đặt khóa công khai thử vào biến `KIVARO_KEY_XML` (đã có, chỉ chạy ở bản Debug) rồi ký key thử cho từng gói. Không cần khóa bí mật thật, không thêm đường nào khác.

## 2. Mười một chỗ chặn (GV §A4)
| # | Chỗ | Cách làm |
|---|---|---|
| 1 | Đọc cấu hình | `SystemConfig.GetBool` hỏi bảng "ép tắt" |
| 2 | Lưu cấu hình | `ConfigViewModel` bỏ mục chưa mua |
| 3 | Đọc thẳng | 4 chỗ trong [phan-a-khao-sat.md](phan-a-khao-sat.md) §4 |
| 4 | Menu, thanh, phím tắt, cảm ứng | Lọc ở `MainMenuBuilder.Build`; chặn cửa chung `ScreenFactory` và nút Tồn kho cảm ứng |
| 5 | Trang chủ | Bỏ ô số liệu và không chạy truy vấn của ô đó |
| 6 | Báo cáo | Lọc ở `ReportMenuTreeBuilder` |
| 7 | Cấu hình hệ thống | Như 2; nhóm trống thì bỏ cả nhóm |
| 8 | Hộp thanh toán | Ẩn ô, **và** kiểm lại ở `TableService.ExecutePayment`, `BillAdjustService.UpdatePaidBill` |
| 9 | Lệnh máy chủ web | Một cửa ở `RemoteOrderRouter.Handle` |
| 10 | Việc nền | Theo bảng §3 của khảo sát |
| 11 | Đổi gói khi app đang mở | §3 dưới |

Lớp dịch vụ của phần bán thêm (kho, công nợ, lương, thẻ, voucher) đã có sẵn chỗ kiểm khóa bản quyền: thêm kiểm gói ngay tại đó cho việc **tạo mới**. Việc hủy hóa đơn bán không kiểm gói.

Câu báo chung: **"Chức năng này chưa có trong gói đang dùng. Liên hệ nơi bán phần mềm để nâng gói."**

## 3. Nhận gói mới khi đang mở app
- `LicenseMonitor` đã hỏi định kỳ và báo thay đổi. `MainForm` hiện dựng menu một lần lúc mở, nên phải viết thêm hàm dựng lại menu, thanh mở nhanh, trang chủ.
- Tab của phần bị mất: đóng. Đang sửa dở thì chờ người dùng lưu hoặc bỏ rồi mới đóng.
- Hóa đơn và hộp thanh toán đang mở: không động tới.
- Tắt màn phụ, TV, màn hình bếp. Cảm ứng dựng lại menu ở lần mở menu kế tiếp.
- Nút người dùng tự ghim trên thanh: ẩn đi, không xóa khỏi tệp lưu; nâng gói thì hiện lại.

## 4. Tiền, kho, nợ khi đổi gói
Đã đúng sẵn theo mã (chưa chạy thử):
- **Hủy hóa đơn** xóa chính các dòng đã ghi, nên trả kho đúng số đã trừ. Hạ gói rồi hủy vẫn trả đủ; hóa đơn thời Cơ bản không có dòng nguyên liệu nên không cộng khống.

Phải sửa:

| # | Chỗ | Nếu để nguyên | Luật |
|---|---|---|---|
| T1 | `BillAdjustService.Update.cs:211` sửa hóa đơn đã thanh toán | App tính lại nguyên liệu theo công thức. Nếu chỉ tắt việc trừ kho khi thiếu gói, sửa hóa đơn cũ sẽ mất dòng nguyên liệu và kho tăng sai. Nâng gói rồi sửa hóa đơn thời Cơ bản thì bị trừ thêm | Theo chính hóa đơn: đã có dòng nguyên liệu thì tính tiếp, chưa có thì không (chốt 2) |
| T2 | `MaterialRegenService` xuất lại định lượng | Nâng gói rồi chạy cho tháng trước: trừ nguyên liệu cả hóa đơn thời Cơ bản | Màn xem trước thêm số hóa đơn chưa từng trừ nguyên liệu, mặc định không đụng tới |
| T3 | Kiểm tồn: `CheckStockForAdditionIn` (4 nơi gọi món), `CheckPaymentStockIn`, `CheckPaidBillUpdateStockIn` | Kho đặt "không cho âm" thì hết tồn là không bán được, mà không có màn nhập kho | Không có `KHO` thì bỏ kiểm (chốt 3) |
| T4 | Nợ cũ: 4 chỗ gọi `GetOldDebtIn` khi thanh toán và sửa, cộng `ServicePrintRepository.cs:115` khi in | Buộc khách trả cả nợ cũ | Không có `CONGNO` thì nợ cũ tính 0, không in dòng nợ (chốt 1) |
| T5 | Khuyến mại ở `TableService.Promotions.cs` | Tắt công tắc không dừng được: công tắc chỉ bỏ "mua X tặng Y", và chỉ khi bật nhiều máy trạm | Không có `KHUYENMAI` thì danh sách khuyến mại rỗng cho hóa đơn mới. Hóa đơn đã thanh toán giữ mức giảm cũ khi sửa |
| T6 | Trạm bếp "chỉ màn hình" (`KitchenPrintCoordinator.Kds.cs`) | Món không ra đâu cả | Không có `BEP` thì coi là in giấy (chốt 11) |

Bổ sung:
- **T3 nhẹ hơn vẻ ngoài:** kho trong `TEMPLATE.FDB` đang cho âm, nên quán mới cài không gặp. Chỉ gặp ở quán tự đổi sang "không cho âm" hoặc tạo kho mới mà không tích ô cho âm.
- **Sửa hóa đơn đang nợ khi không có `CONGNO`:** cho lưu nếu số nợ không tăng.
- **Khách có hóa đơn nợ cũ:** hủy hóa đơn đó vẫn được, nợ giảm theo.
- **Gói Cơ bản bán món pha chế:** không ghi dòng nguyên liệu. Hàng thường (lon, chai) vẫn trừ tồn ngầm, đúng GV §A5.
- **Vừa nâng lên có `KHO`:** nhắc một lần "Nên kiểm kê trước khi dùng số tồn".
- **Có `KHO`, không có `CONGNO`:** phiếu nhập mới phải trả đủ (chốt 5).

## 5. Nghiệm thu
Chạy trên bản chép CSDL, bản Debug, key giả theo gói. Tất cả **chưa kiểm**.

- [ ] G1. Key mẫu GV §A6 đặt ngày 25/12/2026: hợp lệ, có `KHO`, `BEP`; không có `TV`, `THETRATRUOC`.
- [ ] G2. Key không có `features`, có `features` nhưng thiếu `GOI`, và dùng thử: đủ chức năng. Mã lạ không gây lỗi.
- [ ] G3. Với từng gói: menu, thanh, trang chủ, báo cáo, cấu hình, cảm ứng đúng bảng khảo sát; không có mục xám.
- [ ] G4. Bật thẳng công tắc trong CSDL: chức năng chưa mua vẫn không chạy.
- [ ] G5. Vào Cấu hình bằng gói Cơ bản, đổi một mục rồi lưu: công tắc của phần chưa mua giữ nguyên giá trị trong CSDL.
- [ ] G6. Gọi `/kds`, `/cd`, `/tv` khi chưa mua: 403 và câu báo. Gọi món, chuyển bàn, thu tiền bằng điện thoại vẫn chạy.
- [ ] G7. Bán ly cà phê có sữa 30 ml ở Chuyên nghiệp, hạ Cơ bản, hủy: tồn sữa tăng đúng 30 ml.
- [ ] G8. Bán ở Cơ bản, nâng Chuyên nghiệp, hủy: tồn sữa không đổi.
- [ ] G9. Như G7 nhưng **sửa ghi chú** thay vì hủy: tồn sữa không đổi. Như G8 nhưng sửa: tồn sữa không đổi.
- [ ] G10. Khách nợ 200,000, gói Cơ bản, bill 50,000: thu 50,000 là đóng được; công nợ trong CSDL vẫn 200,000. Khách đưa 40,000 thì không đóng được.
- [ ] G11. Kho không cho âm, tồn 0, gói Cơ bản: bán được.
- [ ] G12. Đang có khuyến mại giảm 10% và công tắc bật, gói Chuyên nghiệp: bill mới không giảm. Sửa hóa đơn cũ đã giảm 10%: tiền giữ nguyên.
- [ ] G13. Trạm "chỉ màn hình", bỏ `BEP`, gửi bếp: ra giấy đúng một lần.
- [ ] G14. Đang mở bill dở thì nhận gói thấp hơn: bill còn nguyên, thu tiền được; menu đổi ngay.
- [ ] G15. Rút mạng: giữ gói của key đang có.
- [ ] G16. Xuất dữ liệu ở gói Cơ bản: vẫn đủ bảng kho và công nợ.
- [ ] G17. Bản Release: đặt `KIVARO_KEY_XML` không có tác dụng.
