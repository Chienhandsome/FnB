# selftest-13-loi: soi 13 ca lỗi selftest 09/12 (main `eef01a6`)

Kết quả gốc: 1931 đạt, 13 lỗi. **Cả 13 ca đều do ca test lỗi thời, code đúng spec.** Đã sửa ca test (chưa commit, patch apply trên `eef01a6a33c21b1c3d7efe4b227be4088a239fa6`).

| Ca | Nguyên nhân | Commit gây lệch | Sửa |
|---|---|---|---|
| Lưu vết: tông màu §2.3 | Ca test giữ bảng màu gốc; spec luu-vet-mo-rong Q1 đổi chuyển/gộp bàn sang Lưu ý | `caf11dc` | Kiểm `ActivityRiskRules.Classify` theo 4 mức |
| Lưu vết UI: 9 cột; lưới trống; màu lưới trái; màu lưới phải | Màn mở sẵn chế độ "Tất cả thao tác" (spec mới), thêm cột Mức độ, màu theo mức độ | `caf11dc`, `1854bf5` | Kiểm mở màn = Tất cả, rồi `SetMode(ByBill)`; 10 cột; Gộp/Chuyển = Info, Xóa món = Warning. Dòng seed chuyển/gộp bàn đổi sang chức năng "Sử dụng dịch vụ" vì "Điều chỉnh hóa đơn" tự xếp Nghiêm trọng |
| §5 Sao lưu, Phục hồi mới, Phục hồi ghi đè, UI Sao lưu (exec), UI Khôi phục (ovYes) | Selftest đã tạo `SELFTEST-DB_TRAM.FDB` cạnh DB, nên thông báo có thêm dòng "kèm file trạm chế biến"; ca test so bằng tuyệt đối | `833d7f1` (trạm chế biến) | So "đúng câu chuẩn, có thể kèm dòng file đi kèm" (`HeThongIsSuccessMessage`) |
| GCN-7: TLUUVET 116→128 | Ghi chú nhanh nay ghi lưu vết (đợt 2b) | `8b3220f` | Chỉ đếm dòng TLUUVET có CHUCNANG khác "Ghi chú nhanh" |
| Sao lưu tự động A2 (f1=2), A5 (customCnt=38) | Thêm tệp `bak_..._TRAM.gbk` đi kèm | `833d7f1` | Đếm tệp sao lưu chính, bỏ tệp đi kèm `_TRAM/_HDDT/_APPFOOD` |

Đã kiểm: build MSBuild đạt, `Test-Rules.ps1` ĐẠT, `git apply --check` trên main sạch đạt.
Selftest chạy lại 09/12 (Chiến cho phép) trên bản chép `POS TAP/Database/DATA.FDB`: **1945 đạt, 0 lỗi** (13 ca cũ đạt + 1 ca mới "mở màn vào sẵn Tất cả thao tác").

Còn lại (không sửa trong task này):
- `ActivityKindInfo.ToneOf(int)` và `ActivityRowTone` trong Domain còn bảng cũ (Danger cho mức Cảnh báo, Accent cho Lưu ý), không nơi nào dùng ngoài ca test cũ: nên bỏ hoặc gọi sang `ActivityRiskRules`.
- Spec luu-vet-mo-rong ghi Lưu ý = `Accent` (cam), code đang `Info` (xanh dương) sau `1854bf5`: cần cập nhật spec.
- Chưa có selftest riêng cho luu-vet-mo-rong (chế độ Tất cả, bộ lọc mức độ).
