# HĐĐT — kết nối Bkav eHoaDon

- Trạng thái: **Đã duyệt** (05/12/2026, Chiến: "Duyệt, làm VNPT"); đã làm, chưa thử với tài khoản thật. Brief: `docs/briefs/hddt-4-ncc.md`
- Phần chung: [`hoa-don-dien-tu`](../hoa-don-dien-tu/index.md); quy ước lớp nhà cung cấp: [`nha-cung-cap.md` §5](../hoa-don-dien-tu/nha-cung-cap.md).

## Bối cảnh
Tài liệu: `eHoaDon_WebService_Interface`, `FAQ_WebServices_Bkav`, demo ASP.NET (`DemoWSeHoaDon_Bkav`). Bkav dùng **SOAP**, một hàm `ExecCommand`, dữ liệu nén + mã hóa AES-256. Có máy thử `wsdemo`.

## Mục tiêu
Có PartnerGUID + PartnerToken do Bkav cấp (tài khoản đã cấu hình HSM) → nhập vào → xuất được hóa đơn máy tính tiền, tra lại, tải PDF, lập thay thế.

## Phạm vi
- Làm: 8 hàm của `IEInvoiceProvider`; ký bằng HSM của Bkav (lệnh 205) hoặc Bkav tự ký.
- KHÔNG làm: ký USB Token, hủy, điều chỉnh, phiếu xuất kho, gửi email/SMS (để Bkav tự gửi theo cấu hình tài khoản).
- KHÔNG đưa `RemoteCommand.dll` của demo vào app (thư viện đóng, tải từ ngoài): tự viết phần nén/mã hóa (§1 nghiep-vu), đối chiếu với demo trên máy thử.

## Máy chủ
| | Địa chỉ |
|---|---|
| Thật | `https://ws.ehoadon.vn/WSPublicEHoaDon.asmx` |
| Thử (`--hddt-may-thu`) | `https://wsdemo.ehoadon.vn/WSPublicEhoadon.asmx` |

## Ô cấu hình (`Fields`)
| Key | Nhãn | Bắt buộc | Bí mật | Ghi chú |
|---|---|---|---|---|
| `partnerGuid` | PartnerGUID | có | có | Bkav cấp |
| `partnerToken` | PartnerToken | có | có | dạng `<Key base64>:<IV base64>` |
| `taxCode` | Mã số thuế bên bán | có | | |
| `templateCode` | Mẫu số | có | | mặc định `1` (§5.5 chung) |
| `symbol` | Ký hiệu | có | | ví dụ `C26MAA` |
| `autoSign` | Bkav tự ký (có/không) | | | mặc định `không`: app gửi lệnh ký 205 |

## File phần
- [`nghiep-vu.md`](nghiep-vu.md): gói lệnh, ánh xạ hàm, dựng hóa đơn, trạng thái, lỗi.
- [`nghiem-thu.md`](nghiem-thu.md): acceptance criteria, kế hoạch, câu hỏi mở.
