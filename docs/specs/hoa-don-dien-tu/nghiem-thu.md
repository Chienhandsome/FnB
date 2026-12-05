# Nghiệm thu, kế hoạch, câu hỏi mở — Hóa đơn điện tử phần chung

Quay lại [`index.md`](index.md). `§` = [`nghiep-vu.md`](nghiep-vu.md), `GD` = [`giao-dien.md`](giao-dien.md), `NCC` = [`nha-cung-cap.md`](nha-cung-cap.md).

## 1. Tiêu chí nghiệm thu

Kiểm trên **bản chép** CSDL, chạy app với `--hddt-gia-lap`. Không chạy selftest khi chưa hỏi Chiến.

### File và cấu hình
- [ ] Mở tab HĐĐT lần đầu trên `X.fdb` tạo `X_HDDT.FDB` cùng thư mục; `DATA.FDB` không đổi cấu trúc (so danh sách bảng, cột trước/sau).
- [ ] Đăng nhập mà không mở HĐĐT thì không tạo file.
- [ ] Người không phải admin không thấy "Cấu hình kết nối" (menu, Truy cập nhanh).
- [ ] Lưu cấu hình Đang dùng khi chưa kiểm tra kết nối hoặc chưa chọn dải ký hiệu: báo, không lưu.
- [ ] Mật khẩu trong file HĐĐT không đọc được dạng chữ thường (tìm chuỗi mật khẩu trong file = 0 kết quả); mở lại tab ô mật khẩu hiện `●●●`; lưu với ô trống giữ mật khẩu cũ.
- [ ] Chọn môi trường Thật hiện nhãn đỏ ở màn cấu hình và hộp Xuất.

### Xuất và tiền
- [ ] Bill `TONGCONG = 100.000`, `TILETHUE = 0`, 2 dòng 50.000, thuế mặc định 8%: hộp Xuất hiện trước thuế 92.592, thuế 7.408, tổng 100.000.
- [ ] Bill có giảm giá tổng và phí dịch vụ: có dòng chiết khấu và dòng "Phí dịch vụ"; tổng thanh toán = `TONGCONG`.
- [ ] Bill có `TILETHUE = 10`: thuế hóa đơn = `TIENTHUE` của bill; tổng = `TONGCONG`.
- [ ] Bill có `TILETHUE = 7`: chặn xuất, báo thuế suất không hợp lệ.
- [ ] Bill có làm tròn (`roundStep` 1.000) mà cộng dòng lệch `TONGCONG`: phần lệch vào dòng chiết khấu, tổng vẫn = `TONGCONG`.
- [ ] Hình thức thanh toán: bill chỉ tiền mặt → "Tiền mặt"; chỉ chuyển khoản → "Chuyển khoản"; trộn → "Tiền mặt/Chuyển khoản".
- [ ] Bill có khách: ô người mua điền sẵn từ `DKHACHHANG`; sửa ô trong hộp không đổi `DKHACHHANG`.
- [ ] Có MST mà thiếu tên đơn vị hoặc địa chỉ: không cho Xuất. MST sai độ dài, email sai dạng: báo.
- [ ] Bill chưa thanh toán, đã hủy, `TONGCONG = 0`, cửa hàng chưa cấu hình: nút Xuất mờ, rê chuột có lý do.

### Trạng thái và chống trùng (dùng mã MST giả lập, NCC §2)
- [ ] MST khác → Thành công, có số HĐ, mã CQT; Tải PDF mở được file.
- [ ] `0000000001` → Lỗi; Xuất lại tạo dòng mới, khóa đuôi `-2`.
- [ ] `0000000002` → Chưa rõ; nút Xuất/Gửi lại mờ; Kiểm tra lại → Thành công, **không** tạo dòng thứ hai.
- [ ] `0000000003` → Chưa rõ; Kiểm tra lại → Lỗi; sau đó mới Xuất lại được.
- [ ] `0000000004` → Đã tạo; Gửi tiếp → Thành công.
- [ ] Bill đã Thành công: không xuất lần hai (nút mờ, cả từ Quản lý bán hàng).
- [ ] Tắt app khi dòng đang `Đang gửi` (giả lập chờ lâu): mở lại thấy `Chưa rõ`.
- [ ] Hai phiên app cùng một CSDL bấm xuất một bill: phiên sau báo "Bill đang được xuất ở máy khác".
- [ ] `HDDT_NHATKY` có dòng cho mỗi lần gọi; tìm mật khẩu/token trong nhật ký = 0 kết quả.

### Bill đổi, sao lưu
- [ ] Sửa bill đã Thành công ở Quản lý bán hàng: hiện cảnh báo; Thôi thì không mở; Tiếp tục thì mở như cũ. Sau khi đổi tiền, danh sách đánh dấu "Bill đã đổi".
- [ ] Hủy bill đã xuất: dòng vẫn hiện trong danh sách, đánh dấu "Bill đã đổi".
- [ ] Sao lưu tay và tự động tạo thêm `_HDDT.gbk`; phục hồi sang CSDL mới tạo kèm `_HDDT.FDB` có đủ dữ liệu. Không có file HĐĐT thì sao lưu chỉ CSDL chính, không báo lỗi.

### Quyền, MISA/FPT (sửa đổi 1)
- [ ] Hộp chọn nhà cung cấp có MISA, FPT ghi "(chưa hỗ trợ)"; không lưu được ở trạng thái Đang dùng.
- [ ] Chưa chọn nhóm nào: thu ngân thấy Danh sách nhưng nút Xuất/Kiểm tra lại/Gửi tiếp/Tải PDF/Lập thay thế mờ; nút Xuất HĐĐT ở Quản lý bán hàng mờ. Admin vẫn xuất được.
- [ ] Admin chọn nhóm Thu ngân, Lưu quyền: thu ngân xuất được; bỏ chọn thì lại mờ. Dịch vụ cũng chặn (gọi thẳng `Issue` bằng phiên thu ngân không có quyền → báo lỗi).

### Hóa đơn thay thế (sửa đổi 1)
- [ ] Bill Thành công, sửa tiền ở Quản lý bán hàng: dòng "Bill đã đổi", nút Lập HĐ thay thế bật; bill chưa đổi thì mờ.
- [ ] Lập thay thế không nhập lý do: không cho gửi.
- [ ] Lập thay thế thành công: tổng hóa đơn mới = `TONGCONG` hiện tại; dòng cũ → "Đã bị thay thế", dòng mới giữ bill, khóa đuôi số lần tiếp theo; "Bill đã đổi" tắt.
- [ ] Thay thế bị Lỗi (MST `0000000001`): dòng cũ vẫn Thành công, lập thay thế lại được. Chưa rõ: phải Kiểm tra lại trước, không lập thêm dòng thay thế thứ hai.
- [ ] Bill đã hủy: nút Lập thay thế mờ, rê chuột có lý do.

### Giao diện
- [ ] 125% DPI, 1366×768: hộp Xuất và tab Cấu hình không cuộn dọc, không cắt chữ (ảnh `--render-screen`).
- [ ] Đổi bảng màu lúc chạy: các màn HĐĐT đổi theo, không còn màu cứng.
- [ ] Build MSBuild cấu hình mặc định không lỗi, không cảnh báo mới.

## 2. Kế hoạch implement

| Bước | Việc | Chỗ chạm |
|---|---|---|
| 1 | Model: `EInvoiceDocument`, `EInvoiceRecord`, `EInvoiceConnection`, enum trạng thái | `Kazuko_FnB.Domain/EInvoice*.cs` (mới) |
| 2 | File HĐĐT: tạo file + bảng nếu chưa có, repository kết nối/hóa đơn/nhật ký | `Kazuko_FnB.Data/EInvoice*Repository.cs` (mới); đọc bill qua repository sẵn có |
| 3 | Mã hóa bí mật DPAPI `LocalMachine` | `Kazuko_FnB.Infrastructure/SecretProtector.cs` (mới, tách khỏi `AppSettings`) |
| 4 | Tính tiền/thuế §5 (hàm thuần, không I/O) | `Kazuko_FnB.Services/EInvoiceCalculator.cs` |
| 5 | `IEInvoiceProvider`, lớp HTTP chung, bộ giả lập, dịch vụ xuất (trạng thái, chống trùng, Lookup) | `Kazuko_FnB.Services/EInvoice/*` |
| 6 | Sao lưu/phục hồi kèm file HĐĐT | `DatabaseMaintenanceService`, `AutoBackupService` |
| 7 | Menu, tab Cấu hình, tab Danh sách, hộp Xuất | `Shell/ExtraMenu.cs`, `Kazuko_FnB.UI/EInvoice/*` (mới), `ScreenFactory` |
| 8 | Nút Xuất HĐĐT và cảnh báo ở Quản lý bán hàng | `SalesManageView.Actions.cs` (+ file mới nếu vượt 500 dòng) |
| 8a | Sửa đổi 1: MISA/FPT, bảng `HDDT_QUYEN` + màn chọn nhóm + chặn ở dịch vụ, `Replace` (interface, giả lập, dịch vụ, hộp 4a, nút ở Danh sách); nâng phiên bản file HĐĐT lên 2 (thêm bảng/cột cho file đã tạo ở phiên bản 1) | `Kazuko_FnB.*/EInvoice*`, `EInvoiceStore` |
| 9 | Kiểm theo §1: build, script PowerShell 32-bit gọi `EInvoiceCalculator` và dịch vụ giả lập trên bản chép, ảnh `--render-screen` | — |

- Không migration cho `DATA.FDB`. File HĐĐT có số phiên bản cấu trúc (bảng `HDDT_PHIENBAN`) để nâng cấp về sau.
- Mỗi file `.cs` mới ≤ 500 dòng.

## 3. Rủi ro

- **Mất file HĐĐT** (chép mỗi `DATA.FDB` sang máy khác, quên file kèm): app không biết bill nào đã xuất, có thể xuất trùng. Giảm: sao lưu kèm (§8); khóa chống trùng giữ nguyên theo `TDONHANG.ID` nên nhà cung cấp có khóa sẽ báo trùng.
- **Bill sửa sau khi xuất:** cảnh báo + người dùng tự bấm Lập HĐ thay thế (sửa đổi 1). Quên bấm thì hóa đơn lệch bill; danh sách vẫn đánh dấu "Bill đã đổi" để rà.
- **Thay thế sai luật** (trường hợp lẽ ra phải điều chỉnh, hoặc thiếu biên bản): kế toán phải chốt trước khi dùng thật (câu hỏi mở 7).
- **Tách thuế từ giá đã gồm thuế** có thể lệch 1–2 đồng so với cách nhà cung cấp tự tính lại; mỗi spec nhà cung cấp phải kiểm trên môi trường thử.
- **Không có tài khoản thử** thì lớp từng nhà cung cấp chỉ viết theo tài liệu, không kiểm được.
- DPAPI phạm vi máy: cài lại Windows hay đổi máy phải nhập lại mật khẩu.

## 4. Câu hỏi mở (không chặn phần chung, chốt khi duyệt hoặc ở spec nhà cung cấp)

1. **Giảm giá tổng** ghi thành dòng chiết khấu thương mại (đề xuất) hay chia nhỏ vào từng dòng hàng? Ví dụ bill 100.000 giảm 10.000: (a) 2 dòng 50.000 + 1 dòng chiết khấu −10.000; (b) 2 dòng 45.000.
2. **Phí dịch vụ** có chịu cùng thuế suất mặc định không (đề xuất: có)?
3. ~~MISA, FPT~~ — Chiến chốt: giữ, chưa triển khai (sửa đổi 1).
4. **MobiFone** chống trùng bằng gì? Cần hỏi MobiFone có trường khóa riêng không; URL `0318621270.mobifoneinvoice.vn` là môi trường thử hay thật.
5. **VNPT Client-Id** cấp cho từng khách hay cho công ty làm tích hợp?
6. ~~Quyền xuất~~ — Chiến chốt: admin chọn nhóm (sửa đổi 1).
7. **Thay thế hay điều chỉnh:** Chiến chốt 05/12 **giữ thay thế**. Vẫn hỏi kế toán trước khi dùng thật: có trường hợp bắt buộc **điều chỉnh** không (nếu có thì chỉ đổi phần tính tiền sang ghi chênh lệch, luồng giữ nguyên)? Có cần biên bản thỏa thuận với người mua không? Bill bị hủy sau khi xuất thì xử lý thế nào (hủy hóa đơn, điều chỉnh giảm hết)?
