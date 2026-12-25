# Trả món báo bếp

- 25/12/2026: đã lên `main`, commit `52d7153`. Spec [`../specs/tra-mon-bao-bep.md`](../specs/tra-mon-bao-bep.md), issue #149. agy viết 1 vòng, Claude kiểm và sửa 1 đợt.
- Lỗi cũ: tắt tự in thì trả món rồi thanh toán không báo bếp; màn hình bếp không trừ món trả vì dòng trả mang ghi chú "Trả đồ".
- Nay: trả bằng Kiểm đồ thì gửi hủy ngay; giảm món rồi thanh toán thì gửi hủy trước khi đóng hóa đơn (máy bàn, cảm ứng, điện thoại, gộp bàn). Máy in lỗi thì hỏi, mặc định Không; điện thoại vẫn thanh toán và cảnh báo.
- Code chính: `KitchenReturnRules*.cs` (chọn ghi chú bị hủy, bù trừ), `TableService.Print.Cancel.cs`, `KitchenPrintCoordinator.Cancel.cs`. `TINCHEBIEN` vẫn ghi dòng thô "Trả đồ" (`RecordRows`).
- Claude sửa lỗi: trả món rồi đổi ghi chú hoặc xóa dòng gốc thì bếp nhận nhầm món mới (Chiến đồng ý cho Claude tự sửa).
- Đã kiểm: build, `Test-Rules.ps1`; N1–N11 trên bản chép `TEMPLATE.FDB`, máy in giả; mô phỏng 20.000 hóa đơn.
- Chưa kiểm: selftest (ca mới chưa chạy lần nào), máy in thật, trang màn hình bếp trên trình duyệt, in giấy khi thanh toán từ điện thoại.
- Ngoài spec: hủy cả bàn thì trạm giấy vẫn không có phiếu hủy.
