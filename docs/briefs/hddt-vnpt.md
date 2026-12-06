# HĐĐT — kết nối VNPT (05/12/2026)

Spec: `docs/specs/hddt-vnpt/` (Chiến duyệt 05/12). Patch `hddt-vnpt.patch`, base `f99e849` **sau** `hddt-sua-doi-2.patch` và `sua-tab-dang-nhap.patch`. Chưa commit.

## Đã làm
- Phần chung sửa đổi 3: cờ `--hddt-may-thu` (`EInvoiceProviderRegistry.TestServer`), ô "URL máy thử" chỉ hiện khi bật cờ, hộp Xuất ghi "MÁY THỬ – không gửi cơ quan thuế" (màu Info), thông báo có tiền tố `[máy thử host]` để nhật ký ghi máy chủ. `EInvoiceProviderCommon` (Services) + tiền bằng chữ qua `No1Lib.Sys.DocSo.ToVndWords` gán ở `Program.Main`.
- `Services/EInvoice/Vnpt/`: `VnptClient` (đăng nhập, giữ token theo máy chủ+user+MST, 401 → đăng nhập lại gửi lại 1 lần), `VnptRequest` (dựng JSON thuần), `VnptResponse` (đọc, phân loại lỗi), `VnptEInvoiceProvider` (8 hàm). Services tham chiếu thêm `lib/Newtonsoft.Json.dll`.
- Màn cấu hình: tối đa 8 ô riêng (trước 4), phần dưới tự kéo lên theo số ô đang hiện.
- Selftest `EInvoiceVnptTests` (13 mục, đường gửi giả, không mạng) đăng ký trong `RunExtra`.

## Lệch / tự quyết so với spec
- Ô "Loại chữ ký" không bắt buộc: để trống = HSM.
- Dòng "chiết khấu" mang số dương (chênh lệch làm tròn làm tổng tăng) gửi như dòng hàng `TChat 1`, để tổng khớp.
- Thay thế: `Fkey` = khóa của hóa đơn gốc (theo Postman), thêm `NLHDCLQuan` (ngày tạo dòng gốc) và `LDDCTThe` = lý do (theo bảng trường tài liệu). Tài liệu còn ghi kiểu `KHMSHDon;KHHDon;SHDon` cho Fkey: nếu máy thử từ chối thì đổi.
- Không tự gọi `send-tax/send-by-fkeys` (câu hỏi mở 2 spec).

## Đã kiểm
- Build MSBuild đạt. Chụp `--render-screen` tab Cấu hình: VNPT 7 ô (có máy thử), MobiFone 4 ô; hộp Xuất với cờ máy thử.

## Chưa kiểm
- Selftest 06/12 (Chiến yêu cầu): 1871 đạt, 0 lỗi, trên bản chép `POS TAP/Database/DATA.fdb`, commit `26e2f64` (13 mục VNPT đạt hết). Chưa gọi máy chủ VNPT thật/thử nào: tên trường đọc phản hồi (tra cứu, ký hiệu, chứng thư, PDF) đọc mềm theo nhiều tên, phải chốt khi có tài khoản thử.
- Câu hỏi mở spec: ai cấp Client-Id, mã `TSuat` KCT/KKKNT, `HTTToan`.
