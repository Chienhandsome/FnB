# HĐĐT — kết nối Bkav, EasyInvoice, Viettel, MobiFone (05/12/2026)

Spec: `docs/specs/hddt-{bkav,easyinvoice,viettel,mobifone}/` (Chiến duyệt 05/12). Patch `hddt-4-ncc.patch` (một patch cho cả 4 vì dùng chung `EInvoiceProviderShared.cs`), base `f99e849` **sau** `hddt-sua-doi-2.patch` → `sua-tab-dang-nhap.patch` → `hddt-vnpt.patch`. Chưa commit.

## Đã làm
- `Services/EInvoice/EInvoiceProviderShared.cs`: đường gửi HTTP thay được cho selftest, ô Mẫu số/Ký hiệu nhập tay, `EInvoiceTokenCache`, đọc JSON mềm.
- `Bkav/` (SOAP `ExecCommand`, GZip + AES-CBC, 110/120 → 205 → 800/850), `EasyInvoice/` (header MD5, XML bằng `XmlWriter`), `Viettel/` (cookie `access_token`, tra cứu form-urlencoded), `Mobifone/` (`Bear token;ma_dvcs`, `SaveAndSignHoadon78` → `GetById`, tra theo ngày + `sdhang`).
- Registry dùng 4 lớp mới; xóa 4 định nghĩa ô cũ trong `UnsupportedEInvoiceProvider` (còn MISA, FPT).
- Selftest `EInvoice{Bkav,Easy,Viettel,Mobifone}Tests` (10 + 12 + 8 + 9 mục, không mạng) đăng ký trong `RunExtra`.

## Lệch / tự quyết so với spec (đã ghi vào spec)
- EasyInvoice: `Pattern` = Mẫu số + Ký hiệu, `Serial` rỗng (tài liệu VII.1); không có lệnh liệt kê dải → nhập tay, `getInvoiceStrip` chỉ để kiểm; dòng chiết khấu `Feature 3` **số dương** (phụ lục tài liệu), spec cũ ghi âm; máy thử `http://api.softdreams.vn`. Lý do thay thế không có thẻ chữ (chỉ mã `AdjustReplaceReasonCode`) → chưa gửi lý do. Status 5 → Chưa rõ.
- Viettel: KCT → `-2`, KKKNT → `-1` (tài liệu 6.6, ngược spec cũ); gửi `validation = 0` để giữ số tiền; đăng nhập `/auth/login` ở gốc máy chủ; ô Địa chỉ API không bắt buộc; khách lẻ `buyerNotGetInvoice = 1`. **Không** tự Kiểm tra lại sau 30 giây (Chiến chưa trả lời), người dùng bấm Kiểm tra lại.
- Bkav: trạng thái theo spec §4 (2/6 + mã cơ quan thuế → Thành công); 850 gọi theo GUID lấy từ 800.
- MobiFone: tra theo ngày lập ±1 ngày; `SendInvoiceToCQT68` gửi cả `type_cmd` và `mltdiep` = 206; lý do thay thế vào `gchu`.
- Mọi bên: lỗi chắc chắn khi tạo → tra theo khóa, thấy hóa đơn thì trả kết quả tra (chống trùng).

## Đã kiểm
- Build MSBuild x86 đạt, không cảnh báo mới. Chụp tab Cấu hình 4 bên (Bkav có/không cờ máy thử): đủ ô; nhãn Bkav dài bị cắt → đã rút gọn.

## Chưa kiểm
- Selftest 06/12 (Chiến yêu cầu): 1871 đạt, 0 lỗi, trên bản chép `POS TAP/Database/DATA.fdb`, commit `26e2f64` (39 mục của 4 bên đạt hết). Chưa gọi máy chủ thật/thử nào; tên trường phản hồi đọc mềm, chốt khi có tài khoản thử.
- Bkav: kiểu nén/AES là đoán (chưa đọc `RemoteCommand.dll`). EasyInvoice: tên lệnh thay thế đoán `api/business/replaceInvoice`. MobiFone: `type_cmd 206` cho MTT.
