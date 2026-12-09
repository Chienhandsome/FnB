# Gom cấu hình máy in thành một màn

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 09/12/2026, Q1–Q3 theo đề xuất (a))

## Bối cảnh

Hiện nay máy in được cấu hình ở ba chỗ:

| Chỗ | Cấu hình gì | Lưu ở đâu | Cách lưu |
|---|---|---|---|
| Quản trị ▸ "Cấu hình máy in hóa đơn theo khu vực" (`AreaInvoicePrinterDialog`) | Khu vực → máy in **hóa đơn khách** | Tệp cục bộ **của máy này** (`IN_HD_KV_{id}`) | Bấm Lưu |
| Cấu hình toàn hệ thống ▸ trang "Trạm chế biến" (`ConfigDialog.Stations.cs`) | Trạm → máy in **phiếu chế biến**, số liên, đang dùng | `DATA_TRAM.FDB`, **dùng chung mọi máy** | Ghi ngay mỗi thao tác |
| Cấu hình toàn hệ thống ▸ nhóm "In HĐ và in chế biến" | Các cờ `SCONFIG`: bật in theo khu vực, bật in chế biến, số liên… | CSDL, dùng chung | Nút Ghi dữ liệu |

Người dùng muốn "đặt máy in" không biết phải vào đâu. Tên hai chức năng lại dễ nhầm với nhau, và việc một chỗ lưu trên từng máy, một chỗ lưu dùng chung không hề được nói ra.

## Mục tiêu

- Có **một màn "Cấu hình máy in"** để làm cả hai việc chọn máy in. Mỗi phần nói rõ nó in phiếu gì và lưu ở đâu.
- **Không đổi nghiệp vụ in, không đổi cách lưu, không đổi CSDL.**

## Phạm vi

**Làm:**
1. Hộp mới `PrinterSetupDialog`, tiêu đề "CẤU HÌNH MÁY IN", gồm 2 tab:
   - **Tab "Hóa đơn khách — theo khu vực":**
     - Dòng giải thích trên cùng: "Bàn thuộc khu vực nào thì hóa đơn tính tiền in ra máy in đó. Chỉ áp dụng cho **máy tính này**; để trống thì dùng máy in mặc định của Windows."
     - Lưới Khu vực | Máy in hóa đơn. Lưới lấy từ `AreaInvoicePrinterDialog` sang, giữ nguyên.
     - Khi cờ "In hóa đơn theo khu vực" đang tắt thì hiện cảnh báo như hiện nay, kèm nút "Mở cấu hình" dẫn tới nhóm "In HĐ và in chế biến".
   - **Tab "Phiếu chế biến — theo trạm":**
     - Dòng giải thích: "Món thuộc nhóm hàng gán cho trạm nào thì phiếu làm món in ra máy in của trạm đó. **Dùng chung cho mọi máy**; các máy order phải có máy in cùng tên."
     - Lưới và các nút Thêm, Sửa, Xóa, Lên, Xuống, In thử lấy nguyên từ trang Trạm chế biến sang.
     - Thêm một dòng chữ mờ: "Gán trạm cho nhóm hàng ở Danh mục nhóm mặt hàng ▸ Sửa nhóm."
2. **Cách lưu thống nhất là ghi ngay:** đổi máy in của một khu vực là ghi luôn vào tệp cục bộ, giống trạm. Hộp chỉ còn nút **Đóng**. **[mặc định Claude]**
3. Menu Quản trị: đổi tên mục thành **"Cấu hình máy in"**, mở hộp mới. Quyền giữ nguyên ("Cấu hình toàn hệ thống"). Nút trên thanh công cụ vẫn tên ngắn là "Máy in".
4. Hộp Cấu hình toàn hệ thống: **bỏ trang "Trạm chế biến"**, thay bằng nút "Cấu hình máy in…" đặt ở nhóm "In HĐ và in chế biến" (xem Q2).
5. Sửa các chỗ đang trỏ tới vị trí cũ:
   - nút Danh mục của combo Trạm trong hộp sửa nhóm hàng mở hộp mới ở tab Phiếu chế biến;
   - câu hướng dẫn trong hộp In chế biến (F10) và trong màn AppFood đổi "Cấu hình ▸ Trạm chế biến" thành "Quản trị ▸ Cấu hình máy in".
6. Bỏ `AreaInvoicePrinterDialog` và trang Stations sau khi đã dời code sang hộp mới. Mỗi file mới không quá 500 dòng. Selftest cũ phải vẫn biên dịch được; nếu tham chiếu thì đổi sang lớp mới.

**Không làm:**
- Không đổi logic chọn máy in khi in (`KitchenPrintRules`, `ServiceInvoicePrintCoordinator`, `KitchenPrintCoordinator`).
- Không dời các cờ `SCONFIG` ra khỏi hộp Cấu hình (xem Q2).
- Không đổi cách lưu: khu vực vẫn lưu cục bộ, trạm vẫn ở `DATA_TRAM.FDB`.

## Câu hỏi cho Chiến

- **Q1. Đặt hộp mới ở đâu?**
  - (a) Menu Quản trị, ngay chỗ mục cũ. **Đề xuất (a).**
  - (b) Thêm cả vào menu Hệ thống.
- **Q2. Các cờ in (bật in theo khu vực, bật in chế biến, số liên…) để ở đâu?**
  - (a) Giữ ở Cấu hình toàn hệ thống, thêm nút dẫn qua lại giữa hai hộp. **Đề xuất (a)**, vì các cờ này thuộc `SCONFIG` dùng chung, dời đi sẽ phải tách nhóm cấu hình.
  - (b) Dời cả các cờ in sang hộp mới, thành tab thứ ba "Tùy chọn in".
- **Q3. Lưu máy in theo khu vực thế nào?**
  - (a) Ghi ngay khi đổi, giống trạm. **Đề xuất (a).**
  - (b) Giữ nút Lưu như hiện nay.

## Nghiệm thu

1. Quản trị ▸ Cấu hình máy in mở hộp 2 tab. Màn 1366×768 không phải cuộn dọc. Màu lấy từ theme.
2. Tab Hóa đơn khách: đổi máy in của một khu vực, đóng rồi mở lại thì vẫn giữ. Máy khác không bị ảnh hưởng. In hóa đơn bàn thuộc khu vực đó ra đúng máy in, như trước khi sửa.
3. Tab Phiếu chế biến: thêm, sửa, xóa, đổi thứ tự trạm và in thử chạy y như trang cũ. Phiếu F10 in theo trạm đúng như trước.
4. Hộp Cấu hình toàn hệ thống không còn trang Trạm chế biến. Nút "Cấu hình máy in…" mở đúng hộp mới.
5. Nút Danh mục ở combo Trạm (hộp sửa nhóm hàng) mở hộp mới ở tab Phiếu chế biến. Đóng hộp xong thì combo tải lại danh sách trạm.
6. Không còn chữ "Cấu hình ▸ Trạm chế biến" trong giao diện.
7. Build đạt, không có cảnh báo mới. Test-Rules đạt.

## Kế hoạch

Một vòng agy:
- tạo `Dialogs/PrinterSetupDialog*.cs` (tách mỗi tab một file partial);
- dời code từ `AreaInvoicePrinterDialog.cs` và `ConfigDialog.Stations.cs` sang;
- sửa `MainMenuBuilder`, `ScreenFactory`, `ToolbarShortTitles`, `ConfigViewModel` (bỏ nhóm Trạm), `ProductGroupEditDialog`, `KitchenPrintDialog`, `AppFoodOrdersPanel`;
- cập nhật csproj UI.

## Rủi ro

- Lưu vết hiện ghi chức năng "Trạm chế biến" (đợt 2b). Phần này giữ nguyên tên chức năng, để lọc lưu vết vẫn khớp.
- Selftest `SelfTest.AreaInvoicePrinter` và các ca kiểm trang Trạm cần đổi lời gọi. Kiểm chỉ bằng build, không chạy selftest.
