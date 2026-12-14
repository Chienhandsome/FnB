# quet-cccd-nhan-vien — Quét CCCD cho nhân viên

Spec: `docs/specs/quet-cccd-nhan-vien.md` (ĐÃ DUYỆT 14/12). Patch `quet-cccd-nhan-vien.patch`, áp **sau** `nang-cap-csdl.patch` và `mst-nha-cung-cap.patch` (base `64d0144`). Chưa commit.

## Đã làm
- `EmployeeRow`: IdCardNumber, BirthDate, Gender (1/0/null), IdCardIssueDate. `EmployeeRepository.IdCard.cs`: đọc/ghi 4 cột bằng truy vấn riêng, `FindIdCardOwnerIn` (nhân viên đang hoạt động).
- `EmployeeService.Save`: số CCCD 12 chữ số hoặc rỗng; trùng → "Số CCCD đã dùng cho nhân viên '<tên>'.", chặn lưu. Lưu vết giữ nguyên câu cũ (không có số CCCD).
- `Services/IdCardQrParser.cs`: 7 trường `|`, ngày ddMMyyyy, Nam/Nữ → 1/0; sai → "Mã QR không phải CCCD".
- Hộp nhân viên (`EmployeeEditDialog.IdCard.cs`): 2 hàng dưới Địa chỉ — Số CCCD + Ngày cấp; Ngày sinh + Giới tính + nút "Quét CCCD". Hộp `IdCardScanDialog`: một ô, Enter nhận cả chuỗi. Tên/Địa chỉ khác thì hỏi ghi đè một lần. CSDL không có cột → không dựng nhóm này.

## Đã kiểm
- Build 0 lỗi, Test-Rules ĐẠT.
- Bộ đọc QR: 2 chuỗi đúng (Nam, Nữ, có/không CMND cũ) đọc đủ; số 11 chữ số, ngày 32/13, chuỗi rác → sai.

## Chưa kiểm (bấm tay)
- Chưa có CCCD thật / máy quét 2D: định dạng QR chưa đối chiếu thẻ thật (spec §1 yêu cầu ghi mẫu đã che số).
- Hộp nhân viên: dán chuỗi mẫu → điền 6 ô; trùng số → chặn, nêu tên; hộp không cuộn dọc ở 1366×768 (cao thêm 2 hàng). Chưa chụp màn.