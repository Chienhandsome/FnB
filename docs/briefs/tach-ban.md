# Brief: Tách bàn

Spec: [tach-ban.md](../specs/tach-ban.md) (ĐÃ DUYỆT 14/12). Patch `tach-ban.patch`, apply sau `tra-no-ncc-theo-phieu` (chuỗi trên base 64d0144). Chưa commit.

## Đã làm
- Service `TableService.SplitTable` (`TableService.SplitTable.cs`), luật thuần `TableSplitRules.cs`, model `SplitTableModels.cs`.
  - Nhiều dòng, một transaction; đích trống mở bill mới (số bill như Mở bàn, chép khách hàng, % phí DV, thuế suất; không giảm bill), giữ đơn giá dòng.
  - Tách hết: đích trống gọi `MoveTable`, đích có khách gọi `MergeTable`; bill có tạm ứng thì chặn tách hết.
  - Giảm tiền cố định của bill lớn hơn tiền hàng còn lại: chặn. Giảm % tự tính lại. Dòng con combo, hàng tặng KM, dòng âm: không tách.
  - In bếp `AdjustKitchenTransferForLineIn`, KDS, KM + tổng hai bill, `TLUUVET` hai bill. Quyền Chuyển mặt hàng + mật khẩu giảm món.
- UI: nút **Tách bàn** dưới Gộp bàn (cột thao tác màn Sử dụng dịch vụ); bước 1 dùng hộp chọn bàn (chế độ mới `SplitTable`, bàn nào cũng được trừ bàn gốc); bước 2 hộp **Tách món** (`Dialogs/SplitTableDialog.cs`): −/+, SL tách / SL dòng, thành tiền, tổng tách, tổng còn lại, Tách hết.

## Kiểm
- Build MSBuild đạt, Test-Rules ĐẠT. Không chạy selftest.
- Script `tachban-check.ps1` trên bản chép DEMO (bật âm kho, 12 bàn thử) đạt các ca §4: 190.000 tách 2 món sang bàn trống (110.000/80.000, bill mới), sang bàn có bill giữ mã, giảm bill 10% chỉ ở gốc, giảm tiền 120.000 > 50.000 còn lại bị chặn, dòng giảm 20% không nhân đôi, VAT 8% tổng hai bill = 8.000, tách hết sang bàn trống giữ mã bill, lỗi giữa chừng không bill nào đổi.
- Ảnh hộp Tách món chụp từ bản build: đúng số, không lệch dòng.

## Chưa làm / chưa kiểm
- Chưa kiểm: bill có tạm ứng (ca chặn tách hết), tách hết sang bàn có khách, in bếp 2/3, combo. Cần test tay.
- Chưa có selftest cho tách bàn (đề xuất viết + chạy khi Chiến đồng ý).
- Màn cảm ứng: có nút Tách bàn (cột trái, dưới Gộp bàn), dùng cùng hộp Tách món; chưa chụp ảnh màn cảm ứng. Order từ xa (§5) chưa làm (spec: làm sau khi qua nghiệm thu §4).
- Nhân viên bán hàng: bill dịch vụ bản viết lại chưa lưu nhân viên nên không có gì để chép.
- Nếu apply cùng `am-kho-theo-kho`: `SystemConfig.ChoPhepAmKho` trong `TableService.SplitTable.cs` (2 chỗ) đổi thành `false` như patch đó làm với các hàm khác.

## Checklist bấm tay
1. Bàn có 3 món, Tách bàn → chọn bàn trống → tách 1 món: bàn đích có bill mới, giá giữ nguyên.
2. Tách sang bàn có khách: món cộng vào, mã bill đích không đổi.
3. Tách hết sang bàn trống: bàn gốc trống, bill giữ mã. Bill có tạm ứng: bị chặn.
4. Món đã in bếp: tách xong không in lại phiếu bếp.
