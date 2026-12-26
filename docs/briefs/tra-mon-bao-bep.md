# Trả món báo bếp

- 25/12/2026: đã lên `main`, commit `52d7153`. Spec [`../specs/tra-mon-bao-bep.md`](../specs/tra-mon-bao-bep.md), issue #149. agy viết 1 vòng, Claude kiểm và sửa 1 đợt.
- Lỗi cũ: tắt tự in thì trả món rồi thanh toán không báo bếp; màn hình bếp không trừ món trả vì dòng trả mang ghi chú "Trả đồ".
- Nay: trả bằng Kiểm đồ thì gửi hủy ngay; giảm món rồi thanh toán thì gửi hủy trước khi đóng hóa đơn (máy bàn, cảm ứng, điện thoại, gộp bàn). Máy in lỗi thì hỏi, mặc định Không; điện thoại vẫn thanh toán và cảnh báo.
- Code chính: `KitchenReturnRules*.cs` (chọn ghi chú bị hủy, bù trừ), `TableService.Print.Cancel.cs`, `KitchenPrintCoordinator.Cancel.cs`. `TINCHEBIEN` vẫn ghi dòng thô "Trả đồ" (`RecordRows`).
- Claude sửa lỗi: trả món rồi đổi ghi chú hoặc xóa dòng gốc thì bếp nhận nhầm món mới (Chiến đồng ý cho Claude tự sửa).
- Đã kiểm: build, `Test-Rules.ps1`; N1–N11 trên bản chép `TEMPLATE.FDB`, máy in giả; mô phỏng 20.000 hóa đơn.
- Selftest 25/12 (mốc `b67cc6f` 2594 đạt, 41 lỗi; `52d7153` 2612 đạt, 43 lỗi): không hỏng ca cũ; 2 ca mới lỗi. N4: ca kiểm đòi "+1" trong khi phiếu in "1". N8: lỗi thật, trả ly không ghi chú rồi xóa dòng đó thì phiếu hủy và màn hình bếp sai ly.
- 26/12 Claude sửa (Chiến cho phép), commit `c54b61c`: `KitchenReturnRules` nhận ly của dòng trả qua phần topping trong ghi chú, không dò theo các dòng khác của hóa đơn; sửa ca N4. Build đạt, `Test-Rules.ps1` ĐẠT, ca N1–N11 và mô phỏng có dòng hóa đơn, topping (20.000 hóa đơn, bản cũ lỗi) đạt. Selftest: 2614 đạt, 41 lỗi (đều có sẵn từ mốc), 20/20 ca trả món đạt.
- Chưa kiểm: máy in thật, trang màn hình bếp trên trình duyệt, in giấy khi thanh toán từ điện thoại.
- 26/12 thêm phiếu hủy khi hủy cả bàn (spec §6), base `6eb8254`, Claude viết, commit `10ec48e`, đã lên `main`. Code: `CaptureKitchenSnapshotIn` chụp món đã gửi trong transaction hủy, `KitchenReturnRules.CancelAllSent` tính phần hủy, `KitchenPrintCoordinator.PrintCancelledBill` in; gọi từ máy bàn và cảm ứng.
- Đã kiểm phần này: build 0 lỗi, `Test-Rules.ps1` ĐẠT; trên bản chép `TEMPLATE.FDB`, máy in giả: gửi rồi hủy, trả/giảm rồi hủy, chưa gửi, máy in lỗi, máy bàn; mô phỏng 20.000 hóa đơn. Selftest (Chiến cho chạy, 763 giây): 2664 đạt, 1 lỗi; ca mới `SelfTest.KitchenReturn.CancelBill.cs` đạt. Ca lỗi "Thùng rác Nhóm 5 (c) ... Shift+Delete không phải quản trị" không thuộc phần này: hỏng khi cửa sổ khác giành con trỏ bàn phím, chạy lặp 15 lượt thì bản cũ và mới như nhau (không giành: 0 lỗi; giành: lỗi cả 15). Chưa kiểm: máy in thật, ly có topping, gói không có màn hình bếp.
