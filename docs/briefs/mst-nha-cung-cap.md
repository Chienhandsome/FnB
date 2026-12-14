# mst-nha-cung-cap — Mã số thuế NCC, tự tra thông tin

Spec: `docs/specs/mst-nha-cung-cap.md` (ĐÃ DUYỆT 14/12). Patch `mst-nha-cung-cap.patch`, áp **sau** `nang-cap-csdl.patch` (base `64d0144`). Chưa commit.

## Đã làm
- `SupplierRow.TaxCode`; `SupplierRepository`: đọc MASOTHUE bằng truy vấn riêng (CSDL chưa có cột thì bỏ qua), `SaveTaxCodeIn` sau Insert/Update; `TaxCodeSupported` theo `MainDbUpgrade`.
- `SupplierService.Save`: sai dạng → "Mã số thuế phải có 10 số hoặc dạng 10 số-3 số"; rỗng → NULL; cho trùng.
- `Services/TaxCodeLookupService.cs`: GET `api.vietqr.io/v2/business/{10 số đầu}`, timeout 8 s, TLS 1.2, chỉ gửi MST, lỗi mạng không văng.
- `SupplierEditDialog.TaxCode.cs`: ô MST dưới Địa chỉ + chữ trạng thái bên phải; gõ đủ số thì tra, gõ tiếp thì bỏ lần cũ; Tên/Địa chỉ đã có chữ khác thì hỏi ghi đè một lần; tình trạng khác "đang hoạt động" hiện đỏ. Mở hộp sửa không tra. CSDL không có cột → ẩn ô.
- Lưới NCC: cột "Mã số thuế" sau Tên, tìm kiếm có MST.

## Đã kiểm
- Build 0 lỗi, Test-Rules ĐẠT.
- Gọi thật: `0100109106-001` → "TẬP ĐOÀN CÔNG NGHIỆP - VIỄN THÔNG QUÂN ĐỘI", địa chỉ Cầu Giấy; `0000000000` → không tìm thấy. Định dạng: `12345` sai.

## Chưa kiểm (bấm tay)
- Hộp NCC: gõ `0100109106` điền tên/địa chỉ; gõ khi Tên đã có chữ → hỏi ghi đè; rút mạng → "Không kết nối được, nhập tay", vẫn lưu.
- Lưu rồi mở lại: MST hiện ở ô và cột lưới. Chưa chụp màn (không có mã màn cho hộp).