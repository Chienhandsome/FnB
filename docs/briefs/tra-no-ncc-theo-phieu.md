# Brief: Trả nợ NCC theo phiếu nhập

Spec: [tra-no-ncc-theo-phieu.md](../specs/tra-no-ncc-theo-phieu.md) (ĐÃ DUYỆT 14/12). Patch `tra-no-ncc-theo-phieu.patch`, apply sau `nang-cap-csdl` → `mst-nha-cung-cap` → `quet-cccd-nhan-vien` (base 64d0144). Chưa commit.

## Đã làm
- Màn Công nợ NCC: nút **Trả nợ theo phiếu** cạnh Chi trả nợ (Chi trả nợ cũ giữ nguyên).
- Hộp `SupplierDebtPayDialog`: lưới phiếu nhập/nợ đầu còn nợ (Số phiếu, Ngày, Kho, Tổng cộng, Trả lúc nhập, Đã trả hàng, Đã trả sau, Còn nợ, Lần này), phân bổ cũ nhất trước, "Trả hàng chưa gắn phiếu" khi có.
- Lưu (`DebtService.PaySupplierDebt`, một transaction): một phiếu chi `TTHUCHI` LOAI 1, LOAIDOITUONG 3, **LAPHIEUTHUCONGNO 30** (Chiến chốt 14/12, màn Quỹ tự khóa sửa/xóa), số phiếu theo Phiếu chi; dòng `TCHITIETTHANHTOAN`; không sửa `TIENTHANHTOAN`. Chặn: trả quá Còn nợ từng phiếu, tổng vượt nợ NCC, chi tiền mặt vượt quỹ (dùng hàm của Quỹ).
- Lý do chi mặc định: tìm theo tên ("Chi trả nợ", "Trả nợ nhà cung cấp"...; Chiến chốt 14/12), không có thì để trống.
- §2b: phiếu xuất kho có NCC thêm ô **Trả cho phiếu nhập** (bắt buộc khi có NCC, chỉ phiếu nhập cùng NCC, mới nhất trước), lưu `TDONHANGGOCID`. Trả vượt Còn nợ phiếu gốc: cảnh báo sau khi lưu. CSDL chưa nâng cấp: ẩn ô, bỏ qua.

## Kiểm
- Build MSBuild OK, Test-Rules ĐẠT. Không chạy selftest.
- Script trên bản chép CSDL (NCC thử, 2 phiếu 3.000.000 và 2.000.000 còn nợ): trả 4.000.000 → 1 phiếu chi + 2 dòng phân bổ (3tr, 1tr), TIENTHANHTOAN không đổi, nợ NCC 5tr → 1tr; trả quá Còn nợ bị chặn; tiền mặt vượt quỹ bị chặn; xuất trả 400.000 gắn phiếu → Còn nợ phiếu giảm đúng, xuất trả không gắn hiện ở "chưa gắn phiếu".
- Ảnh hộp: scratchpad `trano-dlg.png`, `trano-px.png` (chụp bằng script, không có mã màn render).

## Chưa làm / chưa kiểm
- Q2 (app gốc có ghi TCHITIETTHANHTOAN cho phiếu chi NCC?) chưa đối chiếu: chuột bị chiếm khi điều khiển app gốc.
- Xóa phiếu chi trả nợ ở màn Công nợ: màn Công nợ chưa có chức năng xóa phiếu (khách cũng chưa) → chưa làm.
- Xóa phiếu nhập đang được phiếu xuất trả gắn: liên kết treo, không ảnh hưởng tổng nợ.
- Lưu phiếu xuất trả bằng tay trên app, in phiếu chi: chưa bấm thử.
