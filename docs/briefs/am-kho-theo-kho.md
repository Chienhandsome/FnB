# Brief: Âm kho theo từng kho

Spec `docs/specs/am-kho-theo-kho.md` (ĐÃ DUYỆT 14/12). Base `64d0144`. Patch `am-kho-theo-kho.patch`, chưa commit.

## Đã làm
- `WarehouseRepository.AllowsNegativeStockIn`: đọc `DKHOHANG.CHOPHEPAMKHO` trong cùng giao dịch kiểm tồn.
- Bán hàng: 4 hàm kiểm tồn bỏ qua kho cho âm: gọi món/sửa dòng/mặt hàng mặc định (`CheckStockForAdditionIn`), hàng tặng KM (`TryReserveGiftStockIn`), thanh toán (`CheckPaymentStockIn`, xét từng kho của từng dòng + vật tư), sửa bill đã thanh toán (`CheckPaidBillUpdateStockIn`). Bỏ `SystemConfig.ChoPhepAmKho` (các chỗ truyền cờ cũ nay là `false` = luôn kiểm, hàm kiểm tự xét cờ kho).
- Phiếu nhập/trả, xuất/chuyển kho, kiểm kê, tồn đầu: bỏ nhánh cấu hình toàn hệ thống; cờ kho đã được xét sẵn.
- Hộp kho: ô "Cho phép âm kho" (giữa Cửa hàng và Ghi chú, hộp cao thêm 34px), lưu 30/0, kho mới bỏ tích; `UpdateIn` ghi cột này. Lưới kho đã có cột từ trước.
- Hộp Cấu hình toàn hệ thống: ẩn khóa `ChoPhepAmKho` (`ConfigViewModel.NotShown`); khóa cũ trong `SCONFIG` để nguyên.
- Docs: `danh-muc-kho-hang/nghiem-thu.md` Q2, `su-dung-dich-vu.md` §âm kho. Bằng chứng gốc: `danh-muc-kho-hang/nghiep-vu.md` §2 (form gốc chỉ kiểm tồn khi `CHOPHEPAMKHO == 0`).
- Build 0 lỗi, Test-Rules ĐẠT.

## Chưa làm / chưa kiểm
- `docs/khac-app-goc.md` dòng "Âm kho": file chưa có trên main (chỉ ở thư mục chính), sửa sau khi agy chạy xong.
- Chưa mở app gốc (§5): gốc có ô trên hộp kho không (`giao-dien.md` theo `layout.xml` ghi có; Q2 cũ ghi không).
- Chưa chạy selftest. Ca dựa vào cờ toàn hệ thống sẽ phải sửa: `SalesManage.Repo2` (§6.6 bật/tắt `ChoPhepAmKho`), `ServiceOrder.Payment.Repo2` (§3.7/§6.6), `Warehouse.Ui` ("không có ô âm kho"), các ca `TouchPos.*` đặt `ChoPhepAmKho = 30` để cho bán âm. Selftest chỉ được sửa để biên dịch (đọc `SystemConfig.GetInt`).

## Checklist bấm tay (bản chép DB)
1. Kho A tích "Cho phép âm kho", kho B bỏ tích; bán món trừ kho A vượt tồn → được; trừ kho B → báo không đủ tồn, nêu mặt hàng.
2. Chuyển kho từ B vượt tồn → chặn; từ A → được.
3. Cấu hình toàn hệ thống: không còn ô âm kho. Sửa kho cũ đang 30: hộp hiện đã tích.
