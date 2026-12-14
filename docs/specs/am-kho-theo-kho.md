# Spec: Âm kho theo từng kho

- Trạng thái: **CHỜ CHIẾN DUYỆT**. Chiến chốt 14/12/2026. Base `b227e5a`.
- Loại: **nặng** (kho). Thay chốt 26/11 ("cấu hình toàn hệ thống, mặc định chặn") và Q2 của `danh-muc-kho-hang` ("không có ô trên hộp kho").

## 1. Chốt
- **Chỉ theo từng kho** (như app gốc): cột `DKHOHANG.CHOPHEPAMKHO` (30 = cho âm, 0/NULL = chặn).
- **Bỏ** ô "Cho phép âm kho" ở Cấu hình toàn hệ thống và bỏ `SystemConfig.ChoPhepAmKho` khỏi mọi luật. Khóa `SCONFIG` cũ (nếu có) để nguyên trong DB, không đọc nữa.
- Kho mới: mặc định **chặn** (0).

## 2. Giao diện
- Hộp thêm/sửa kho (`WarehouseEditDialog`): thêm ô tích **"Cho phép âm kho"**. Sửa kho cũ hiện đúng giá trị đang lưu.
- Lưới danh mục kho: cột "Cho phép âm kho" (ô tích chỉ đọc) như `danh-muc-kho-hang/giao-dien.md`.
- Quyền: ai sửa được kho thì sửa được ô này.

## 3. Luật áp dụng (thay mọi chỗ đang đọc `SystemConfig.ChoPhepAmKho`)
| Nơi | File hiện tại | Kho dùng để xét |
|---|---|---|
| Gọi món, sửa dòng, thanh toán | `TableService.cs:294`, `TableService.Lines.cs:30,117` | kho trừ tồn của dòng bill (kho theo khu vực/bàn như luật trừ kho hiện có) |
| Điều chỉnh hóa đơn | `BillAdjustService.Update.cs:53` | như trên |
| Phiếu nhập/trả NCC | `PurchaseService.cs:339` | kho của phiếu |
| Phiếu xuất, chuyển kho | `StockDocumentService.StockCheck.cs:22,68` | kho xuất (chuyển kho: kho nguồn) |
| Kiểm kê | `StockTakeService.cs:370` | kho kiểm kê |
| Tồn đầu | `OpeningStockService.cs:331-333` | kho của phiếu (bỏ nhánh `SystemConfig`) |
- Một bill/phiếu trừ nhiều kho: xét **từng kho** của từng dòng; dòng nào làm kho chặn âm bị âm thì báo như câu hiện có (nêu mặt hàng, tồn hiện có), không lưu gì.
- Đọc cờ trong cùng giao dịch với việc kiểm tồn (không cache cũ).
- Tính lại giá vốn, xuất lại định lượng (`MaterialRegen*`): chỉ cảnh báo như hiện tại, không chặn.

## 4. Nghiệm thu
- [ ] Kho A cho âm, kho B chặn: bán món trừ kho A vượt tồn → được; trừ kho B → bị chặn, câu báo nêu mặt hàng.
- [ ] Phiếu chuyển kho từ kho chặn vượt tồn → chặn; từ kho cho âm → được.
- [ ] Không còn chỗ nào trong code đọc `ChoPhepAmKho` của `SystemConfig` (grep).
- [ ] Hộp cấu hình toàn hệ thống không còn ô âm kho.
- [ ] Cập nhật `docs/khac-app-goc.md` dòng "Âm kho" (về như gốc), `danh-muc-kho-hang/nghiem-thu.md` Q2, `su-dung-dich-vu.md` §âm kho.

## 5. Cần đối chiếu app gốc khi làm
- Gốc có ô này trên hộp kho không (Q2 cũ ghi "không có")? Chiến muốn có, nên làm dù gốc không có; ghi vào `khac-app-goc.md`.
- Gốc xét kho nào khi bán (kho của khu vực hay của mặt hàng)? Bản viết lại đang trừ kho theo luật nào thì giữ luật đó, chỉ đổi chỗ đọc cờ.
