# Nghiệp vụ — Hóa đơn điện tử phần chung

Quay lại [`index.md`](index.md).

## 1. File dữ liệu HĐĐT

- Tên: `<tên file CSDL>_HDDT.FDB`, cùng thư mục với CSDL đang mở (ví dụ `DATA.fdb` → `DATA_HDDT.FDB`). Mỗi CSDL một file HĐĐT, đổi CSDL thì đổi theo.
- Chưa có thì app tự tạo khi mở màn HĐĐT lần đầu (Firebird 2.5 embedded, cùng tài khoản với CSDL chính). Không tạo khi chỉ đăng nhập.
- Không giao dịch chung với `DATA.FDB`: app chỉ **đọc** `DATA.FDB` (bill, dòng, khách, cửa hàng) và **ghi** vào file HĐĐT.
- Bảng (tên cột chốt khi implement, dưới đây là nội dung bắt buộc):

| Bảng | Nội dung |
|---|---|
| `HDDT_KETNOI` | Một dòng mỗi cửa hàng (`DCUAHANGID`, rỗng = không chia cửa hàng): nhà cung cấp, môi trường (Thử/Thật), URL, tài khoản, mật khẩu và khóa bí mật **đã mã hóa**, mã số thuế, tham số riêng (JSON), dải ký hiệu đã chọn (ID và chuỗi ký hiệu), thuế suất mặc định, đang dùng, người và giờ sửa |
| `HDDT_HOADON` | Một dòng mỗi lần xuất: `TDONHANGID`, `SOHD` của bill (chép để hiện), cửa hàng, nhà cung cấp, khóa chống trùng, ID hóa đơn phía nhà cung cấp, ký hiệu, số hóa đơn, mã cơ quan thuế, mã tra cứu, trạng thái (§2), loại (gốc / thay thế), ID dòng bị thay thế và lý do thay thế (§6.1, sửa đổi 1), trạng thái gốc của nhà cung cấp, tổng trước thuế, tiền thuế, tổng thanh toán, thuế suất, thông tin người mua (§4.2), lỗi cuối, số lần gửi, người và giờ tạo/sửa |
| `HDDT_QUYEN` (sửa đổi 1) | Một dòng mỗi nhóm người dùng (`SGROUPUSER.ID`) được thao tác HĐĐT (§7); người và giờ sửa |
| `HDDT_NHATKY` | Mỗi lần gọi nhà cung cấp: giờ, `HDDT_HOADON.ID`, thao tác, mã HTTP, kết quả, thông báo lỗi. **Không** ghi mật khẩu, token, header xác thực, nội dung hóa đơn đầy đủ |

- Một bill chỉ có **một** dòng `HDDT_HOADON` **giữ bill** (ràng buộc kiểm trong code và chỉ mục): dòng ở trạng thái khác `Lỗi`/`Đã bỏ`/`Đã bị thay thế`, trừ dòng thay thế chưa thành công (§6.1).
- Một dòng gốc chỉ có **một** dòng thay thế đang chạy (khác `Lỗi`/`Đã bỏ`) tại một lúc (sửa đổi 1).

## 2. Trạng thái

| Trạng thái | Nghĩa | Thao tác được |
|---|---|---|
| Chưa xuất | Bill đã thanh toán, chưa có dòng `HDDT_HOADON` (chỉ hiện ở lưới, không lưu) | Xuất |
| Đang gửi | Đã ghi dòng và khóa, đang chờ nhà cung cấp trả lời | (không) |
| Chưa rõ | Hết thời gian chờ hoặc mất mạng sau khi đã gửi: **không biết** nhà cung cấp đã tạo hay chưa | Kiểm tra lại |
| Đã tạo | Nhà cung cấp đã tạo hóa đơn, chưa ký hoặc chưa gửi cơ quan thuế | Kiểm tra lại, Gửi tiếp |
| Thành công | Đã ký, đã gửi, có mã cơ quan thuế | Tải PDF, Kiểm tra lại |
| Bị từ chối | Cơ quan thuế không cấp mã / không tiếp nhận | Kiểm tra lại, Đánh dấu bỏ |
| Lỗi | Nhà cung cấp báo lỗi rõ ràng, **chắc chắn chưa tạo** (sai dữ liệu, sai tài khoản) | Xuất lại |
| Đã bỏ | Người dùng đánh dấu bỏ dòng Bị từ chối (có lý do) để xuất lại | (không) |
| Đã bị thay thế (sửa đổi 1) | Dòng `Thành công` đã có hóa đơn thay thế `Thành công` (§6.1) | Tải PDF, Kiểm tra lại |

- Mỗi lớp nhà cung cấp tự ánh xạ trạng thái gốc sang bảng trên ([`nha-cung-cap.md`](nha-cung-cap.md)); trạng thái gốc vẫn lưu để đối chiếu.
- Mở app mà còn dòng `Đang gửi` (app tắt giữa chừng) thì chuyển thành `Chưa rõ`.

## 3. Chống xuất trùng

1. Trước khi gọi nhà cung cấp, ghi dòng `HDDT_HOADON` trạng thái `Đang gửi` kèm **khóa chống trùng** = `TDONHANG.ID` + `-` + số lần (bắt đầu 1). Ghi không được thì không gửi.
2. Khóa được gửi trong trường riêng của nhà cung cấp (Fkey, transactionUuid, PartnerInvoiceStringID, Ikey; MobiFone chưa rõ, xem câu hỏi mở).
3. Thời gian chờ mỗi lần gọi: **90 giây** (mức tối thiểu Viettel yêu cầu). Hết giờ hoặc lỗi mạng → `Chưa rõ`.
4. `Chưa rõ` **không** được gửi lại. "Kiểm tra lại" tra hóa đơn theo khóa: có → cập nhật theo kết quả; nhà cung cấp trả "không có" → `Lỗi`, khi đó mới được xuất lại.
5. Xuất lại sau `Lỗi` hoặc `Đã bỏ` tạo dòng mới với số lần + 1 (khóa mới).
6. Hai máy cùng bấm xuất một bill: máy ghi dòng `Đang gửi` sau thấy đã có dòng và dừng, báo "Bill đang được xuất ở máy khác".

## 4. Luồng xuất

### 4.1. Điều kiện bill
`TDONHANG.LOAI = 0`, `DATHANHTOAN = 30`, `STATUS = 30` (như phạm vi báo cáo, `BillReportScopeSql`), `TONGCONG > 0`, cửa hàng của bill có kết nối đang dùng, và bill chưa có dòng HĐĐT ở trạng thái khác `Lỗi`/`Đã bỏ`. Không thỏa thì nút Xuất mờ, rê chuột hiện lý do.

### 4.2. Người mua
- Mặc định **"Khách lẻ"**: không tên, không mã số thuế.
- Bill có `DKHACHHANGID`: điền sẵn tên (`NAME`), mã số thuế, địa chỉ, email, điện thoại từ `DKHACHHANG`.
- Ô nhập thêm: tên đơn vị, căn cước công dân, mã đơn vị quan hệ ngân sách. Chỉ lưu vào `HDDT_HOADON`, **không** ghi ngược `DKHACHHANG`.
- Kiểm: có mã số thuế thì bắt buộc tên đơn vị và địa chỉ; mã số thuế 10 hoặc 14 ký tự (`0123456789-001`); email đúng dạng nếu có.

### 4.3. Các bước
Chọn bill → hộp Xuất (§4.2, xem trước tiền theo §5) → bấm Xuất → ghi `Đang gửi` (§3) → gọi `Issue` → cập nhật trạng thái → nếu `Đã tạo` mà tài khoản ký trên máy chủ thì gọi tiếp ký/gửi → báo kết quả trong hộp (số hóa đơn, mã cơ quan thuế) và cho Tải PDF.

## 5. Tiền và thuế

Mục tiêu duy nhất: **tổng thanh toán trên hóa đơn = `TDONHANG.TONGCONG`** (số khách trả cho bill này, không gồm `BILLKHAC`).

### 5.1. Dòng hàng
- Lấy dòng như bill in ra (`ServiceInvoicePrintLine`: `TDONHANGCHITIET` bỏ `XUATVATTU = 30`). Dòng con combo không tính tiền riêng thì không đưa lên (xác minh lúc implement theo cách in).
- Mỗi dòng: tên (`TENHANG`, rỗng thì tên mặt hàng), đơn vị tính, số lượng `SLXUAT`, tiền dòng = `THANHTIEN` (đã trừ giảm giá dòng).
- Thêm dòng: **giảm giá tổng** (`TIENGIAMGIA` > 0) thành một dòng chiết khấu thương mại; **phí dịch vụ** (`PHIDICHVU` > 0) thành dòng hàng "Phí dịch vụ".
- Chênh lệch do làm tròn của bill (`roundStep`): `TONGCONG − (Σ tiền dòng − giảm giá + phí + thuế bill)`, khác 0 thì cộng vào dòng chiết khấu (tạo dòng nếu chưa có).

### 5.2. Thuế
- **Bill có `TILETHUE > 0`:** giá trong bill là giá chưa thuế. Thuế suất = `TILETHUE` (chỉ chấp nhận 0, 5, 8, 10; khác thì chặn xuất, báo lỗi). Tiền thuế hóa đơn = `TIENTHUE` của bill; chia cho các dòng theo tỉ lệ tiền dòng, phần lẻ dồn vào dòng có tiền lớn nhất.
- **Bill có `TILETHUE = 0`:** giá đã gồm thuế. Thuế suất r = thuế suất mặc định của kết nối (0, 5, 8, 10, KCT – không chịu thuế, KKKNT – không kê khai nộp thuế). Từng dòng: trước thuế = Làm tròn(tiền dòng ÷ (1 + r)), thuế dòng = tiền dòng − trước thuế. Dòng chiết khấu tách theo cùng cách (số âm).
- Làm tròn đến đồng, **làm tròn nửa lên** (`MidpointRounding.AwayFromZero`).
- Ví dụ (r = 8%): 2 ly trà sữa 50.000 → mỗi dòng trước thuế 46.296, thuế 3.704; cộng trước thuế 92.592, thuế 7.408, **tổng 100.000** = `TONGCONG`.
- Đơn giá gửi lên = trước thuế dòng ÷ số lượng, giữ tối đa 4 số lẻ (nhà cung cấp nhận số lẻ); số lượng giữ nguyên.

### 5.3. Hình thức thanh toán
Theo `TIENMAT`, `CHUYENKHOAN`, `THE` của bill: chỉ tiền mặt → "Tiền mặt"; chỉ chuyển khoản/thẻ → "Chuyển khoản"; còn lại (trộn, công nợ, thẻ trả trước, voucher) → "Tiền mặt/Chuyển khoản". Mỗi lớp nhà cung cấp đổi sang mã riêng.

## 6. Bill bị sửa hoặc hủy sau khi xuất

- Hóa đơn điện tử đã ký và gửi cơ quan thuế **không sửa được**; muốn đổi phải lập hóa đơn thay thế hoặc điều chỉnh qua nhà cung cấp. Đợt này chỉ làm **thay thế** (§6.1).
- Không chặn Quản lý bán hàng / Điều chỉnh hóa đơn (không đổi luồng thanh toán).
- Mở bill đã có HĐĐT `Đã tạo`/`Thành công` để sửa hoặc hủy: hiện cảnh báo "Bill đã xuất hóa đơn điện tử số …; sửa bill không tự sửa hóa đơn điện tử. Phải lập hóa đơn điều chỉnh/thay thế trên trang nhà cung cấp." Người dùng bấm Tiếp tục mới mở.
- Danh sách HĐĐT đánh dấu dòng **"Bill đã đổi"** khi `TONGCONG` hiện tại khác tổng đã xuất, hoặc bill không còn trong `TDONHANG` (đã hủy).
- Cảnh báo hiện lúc bấm **Cập nhật** hoặc **Hủy phiếu** (mở bill trong Quản lý bán hàng chỉ để xem), nhắc thêm "Sau khi sửa, vào Danh sách HĐĐT bấm Lập HĐ thay thế" (sửa đổi 1).

### 6.1. Hóa đơn thay thế (sửa đổi 1)
- **Khi nào được lập:** dòng giữ bill ở trạng thái `Thành công`, đánh dấu "Bill đã đổi", bill vẫn thỏa §4.1 (đã thanh toán, `TONGCONG > 0`). Bill đã hủy thì không lập được (ngoài phạm vi).
- **Người lập:** người có quyền xuất (§7). Bắt buộc nhập **lý do thay thế** (gửi lên nhà cung cấp).
- **Nội dung:** tính lại toàn bộ theo bill hiện tại như hóa đơn mới (§5); người mua mặc định chép từ hóa đơn bị thay thế, sửa được (§4.2). Kèm tham chiếu hóa đơn bị thay thế: ký hiệu, số, ngày, mã cơ quan thuế, ID phía nhà cung cấp.
- **Chống trùng:** như §3, khóa = `TDONHANG.ID` + `-` + số lần tiếp theo của bill. Dòng thay thế có trạng thái riêng theo §2.
- **Giữ bill:** dòng gốc vẫn giữ bill cho tới khi dòng thay thế `Thành công`; lúc đó trong một giao dịch: dòng gốc → `Đã bị thay thế`, dòng thay thế giữ bill. Dòng thay thế `Lỗi`/`Đã bỏ` thì dòng gốc giữ nguyên `Thành công`, lập thay thế lại được.
- Thay thế tiếp một hóa đơn thay thế (bill sửa lần nữa) theo cùng luật.
- **Biên bản với người mua** (nếu luật đòi): app không lập, người dùng tự làm. Câu hỏi mở 7.

## 7. Quyền

`DATA.FDB` không có quyền cho mục này và không đổi cấu trúc, nên:
- **Cấu hình kết nối, chọn nhóm có quyền:** chỉ người dùng `ISADMIN = 1`.
- **Xem Danh sách HĐĐT:** ai đăng nhập cũng xem được.
- **Xuất, Kiểm tra lại, Gửi tiếp, Tải PDF, Lập HĐ thay thế** (sửa đổi 1): admin, và người dùng thuộc nhóm (`SUSER.SGROUPUSERID`) có trong `HDDT_QUYEN`. Chưa chọn nhóm nào = chỉ admin. Nút Xuất HĐĐT ở Quản lý bán hàng theo cùng quyền.
- **Đánh dấu bỏ:** chỉ `ISADMIN = 1`.

## 8. Sao lưu và phục hồi

- Sao lưu tay và sao lưu tự động: có file HĐĐT thì sao lưu kèm thành `<tên file sao lưu>_HDDT.gbk` cùng thư mục.
- Phục hồi: có file `_HDDT.gbk` đi kèm thì phục hồi kèm sang `<CSDL đích>_HDDT.FDB`; không có thì giữ nguyên, báo trong thông báo kết quả.
- Lỗi khi sao lưu file HĐĐT không làm hỏng việc sao lưu CSDL chính; thông báo ghi rõ phần nào lỗi.

## 9. Bảo mật và mạng

- Mật khẩu, token, khóa bí mật (Bkav PartnerToken, VNPT Client-Id nếu là bí mật) mã hóa bằng DPAPI phạm vi **máy** (`LocalMachine`) kèm entropy riêng. Chép file HĐĐT sang máy khác thì phải nhập lại mật khẩu.
- Ô mật khẩu luôn hiện `●●●`; để trống khi lưu = giữ mật khẩu cũ.
- Token đăng nhập chỉ giữ trong bộ nhớ, hết hạn thì đăng nhập lại một lần rồi gọi lại.
- Bật TLS 1.2 trước khi gọi. Môi trường **Thật** hiện nhãn đỏ ở màn cấu hình và hộp Xuất.
