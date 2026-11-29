# Đợt In 2: mẫu in, số phiếu, In danh sách, nhập Excel, Ctrl+P

- Trạng thái: **BẢN NHÁP, CHƯA DUYỆT** (Chiến chốt 28/11 là làm đợt này sau khi xem app gốc; 29/11 đã xem tab Mẫu hóa đơn, chưa xem In danh sách, nhập Excel, Ctrl+P). Không code khi chưa duyệt.
- Ngày: 2026-11-29. Mở rộng `in-xuat-excel/` (P0, P1a, P1b, P2, P3a, P4 đã làm; còn P3b, P5, P6 và các mục dưới).
- Loại: **nặng** (số phiếu đụng đánh số chứng từ; mẫu in có số tiền; nhập Excel ghi giá).

## 1. Mục tiêu
Phần in và cấu hình in của bản mới giống app gốc: chọn và sửa mẫu in, định dạng số phiếu, In danh sách, nhập Excel, Ctrl+P. Không đổi cấu trúc CSDL.

## 2. Phần A: Mẫu hóa đơn (quản lý và sửa mẫu in)
Đã bấm thử app gốc 29/11 (xem `_tmp/origin-shots/doi-chieu.md`, mục "Bổ sung 29/11"). Quyết định ngày 19/11 (`docs/huong-dan-kien-truc-va-ui-cho-claude.md`) đã chốt hướng **làm màn quản lý mẫu in và trình thiết kế nhúng**, với hai điều kiện: giấy phép FastReport (bản Open Source chưa chắc có Designer nhúng) và mật khẩu nhà phát triển **không hard-code**, đổi được trong cấu hình.
- Trong **Cấu hình toàn hệ thống** thêm tab **Mẫu hóa đơn**, khóa bằng mật khẩu nhà phát triển. Chưa mở khóa thì chỉ có dòng "Phần này dành cho nhà phát triển, mời bạn nhập mật khẩu:", ô nhập, nút **Mở khóa**. Mật khẩu **không ghi chữ rõ trong mã, spec hay log**; lưu dạng băm trong cấu hình, Admin đổi được. Mật khẩu ban đầu do Chiến đặt lúc triển khai.
- Sau khi mở khóa: **trái** cây thư mục mẫu (`STEMPLATE.PARENTID/PARENTDIR`, 19 thư mục theo loại chứng từ: Mẫu cơ bản, Chuyển bàn, Phiếu xuất kho, Thống kê, Phiếu nhập kho, Tồn quỹ, Hóa đơn bán hàng, Thống kê mặt hàng bán, Phiếu thu, Phiếu kiểm kê, Phiếu chi, In chế biến, Phiếu chuyển kho, Thống kê doanh thu, Tồn kho, Đặt hàng, Mặt hàng, Báo giá, Bảng lương); **phải** danh sách mẫu của thư mục đang chọn (`STEMPLATE`, `STATUS = 30`); link **Sửa mẫu** góc phải trên.
- **Sửa mẫu** mở **tab mới** trong cửa sổ chính (tên tab = tên mẫu), là **trình thiết kế FastReport** (File/Edit/View/Insert/Report/Data/Help, Data, Properties, Report Title/Summary, tab Code/Page1) và thanh công cụ riêng có **Preview** và nút **"Cập nhật vào cơ sở dữ liệu"** ghi mẫu về `STEMPLATE.TEMPLATE` (không ra file). Thoát khi chưa cập nhật thì hỏi. Có nút khôi phục mẫu gốc (đã chốt 19/11).
- Quyền: chỉ Admin hoặc người có chức năng "Cấu hình toàn hệ thống" và biết mật khẩu. Mọi lần cập nhật mẫu ghi vào lưu vết hoạt động nếu bật.
- **Việc kiểm trước khi code:** giấy phép và DLL FastReport có Designer nhúng được không; mở thử một mẫu thật (mẫu do FastReport phiên bản cũ tạo) trong Designer của bản mới; mẫu sửa xong in đúng ở hộp "CHỌN MẪU IN". Phần này **thay** Q8 của `in-xuat-excel` ("chưa làm Thiết kế mẫu in"): sau khi làm, bật lại lựa chọn "Thiết kế mẫu in" ở hộp chọn mẫu.

## 3. Phần B: tab Số phiếu và bộ sinh số chứng từ — BẢN NHÁP ĐỂ DUYỆT
Loại: **nặng** (đánh số chứng từ). Đã đủ thông tin để làm: nơi lưu, thuật toán đếm và hành vi hộp đều xác minh trên bản chép app gốc (phụ lục cuối mục này). Không đổi cấu trúc CSDL.

### B.0 Hiện trạng bản mới
- Đã có `DocumentNumber` (Domain). `STABLEDESC/SFORM.NOTEMPLATE` được đọc ở **4 chỗ**: Báo giá, Đặt hàng, Phiếu thu/Phiếu chi, Voucher. Chưa có màn sửa mẫu.
- **Các chỗ khác còn ghi cứng mẫu mặc định, không đọc `NOTEMPLATE`:** Phiếu nhập kho (`PurchaseConstants`), Kiểm kê (`StockTakeConstants`), Tăng giảm điểm (`LoyaltyConstants`), Thưởng phạt (`RewardPenaltyText`), Phiếu xuất/chuyển kho (`StockDocumentConstants.NumberTemplateOf`).
- `DocumentNumber` **thiếu so với gốc:** chỉ hiểu `(yy)`, chưa có `(yyyy)`, `(MM)`, `(dd)`; không xử lý hậu tố sau dãy sao (`ExtractSequence` lấy chữ số cuối chuỗi); chưa kiểm số sao tối đa 9; không lọc theo năm/tháng/ngày của **cột ngày** (chỉ dựa vào tiền tố).

### B.1 Quy tắc sinh số (giữ y hệt app gốc)
1. Thay `(yy)`, `(yyyy)`, `(MM)`, `(dd)` theo **ngày của phiếu** (không phải ngày hiện tại).
2. Tìm `(*` đầu tiên và `*)` đầu tiên; N = số sao (1 đến 9). Phần trước là **tiền tố**, phần sau là **hậu tố**. Mẫu không có nhóm `(*…*)` hợp lệ: gốc trả chuỗi rỗng; bản mới báo lỗi rõ ràng, không lưu phiếu rỗng số.
3. Lấy số lớn nhất trong bảng chứng từ thỏa **tất cả**: độ dài = độ dài mẫu − 2; bắt đầu bằng tiền tố; kết thúc bằng hậu tố; nếu mẫu có `(yy|yyyy)` thì năm của cột ngày = năm phiếu; có `(MM)` thì thêm tháng; có `(dd)` thì thêm ngày. Số mới = phần số của số lớn nhất + 1, đệm số 0 đủ N chữ số; chưa có phiếu khớp thì `00…01`.
4. Chỉ nhóm `(*…*)` **đầu tiên** là phần số; nhóm sau (nếu có) giữ nguyên chữ.
5. **Không có bộ đếm lưu riêng:** đếm lại từ chính bảng chứng từ mỗi lần sinh (xóa phiếu cuối thì số đó được dùng lại). Đổi mẫu giữa chừng: số cũ giữ nguyên, số mới bắt đầu lại từ `00…01` theo mẫu mới.
6. Sinh số và ghi phiếu trong **cùng một giao dịch** (như các repository hiện tại) để hai máy không sinh trùng.
7. **Khác gốc (đề xuất, câu B2):** khi hết chỗ (ví dụ `99999` với 5 sao) bản mới **báo lỗi** "Đã hết số của mẫu <mẫu>, đổi mẫu có nhiều chữ số hơn" thay vì sinh `100000` rồi lặp lại (lỗi của gốc, suy ra từ mã, chưa thử).

### B.2 Tab Số phiếu (Cấu hình toàn hệ thống)
- Thêm nhóm **Số phiếu** vào `ConfigDialog`, 11 dòng đúng thứ tự gốc: Báo giá, Hóa đơn nhà hàng, Phiếu nhập kho, Phiếu xuất kho, Phiếu chuyển kho, Phiếu kiểm kê, Đặt hàng, Phiếu thu, Phiếu chi, Phiếu thu công nợ, Bảng lương. Mỗi dòng: nhãn, ô định dạng **chỉ đọc** hiện mẫu đang lưu, nút "…".
- Nút "…" mở hộp **"Cấu hình cách sinh <chứng từ>"** (modal), gồm: ô **Mẫu** (mở ra với mẫu hiện tại, chọn sẵn toàn bộ); bên phải ô một dòng thông tin "Có <10^N − 1> chuỗi từ <mẫu với 0…01> đến <mẫu với 9…9>" (giữ nguyên token ngày, ví dụ "PTX(yyyy)(MM)-001"); khối hướng dẫn (chữ như gốc: `(*)` là phần số tự tăng, tối đa 9, ví dụ `HD(**)` và `HD(***)`; `(MM)`, `(yy)`, `(yyyy)`, `(dd)`; ba dòng "Nếu số có chứa năm / tháng / ngày, (*) sẽ chạy lại từ 01 ở đầu năm / tháng / ngày mới"); nút **Ghi dữ liệu**, **Thoát**.
- **Kiểm tra khi gõ** (khóa "Ghi dữ liệu" và hiện lý do bên phải ô): mẫu trống hoặc không có `(*)` → "Mặt nạ cần phải chứa chuỗi biến đổi (*)" (đúng chữ gốc); số sao > 9 → "(*) có độ dài tối đa là 9" (gốc để chữ này đè vào ô Mẫu và vẫn cho bấm Ghi; bản mới chỉ hiện ở dòng thông tin và khóa nút Ghi). Mẫu hai nhóm `(*)`: chấp nhận như gốc.
- **Ghi dữ liệu** ghi vào đúng nơi lưu của chứng từ (bảng B.3) trong một giao dịch, cập nhật `TIMEMODIFIED`/`USERMODIFIEDID`, đóng hộp, ô định dạng ở tab cập nhật ngay; phiếu tạo **sau đó** dùng mẫu mới (không cần khởi động lại). Phiếu đã có không bị đổi số.
- Quyền: chức năng "Cấu hình toàn hệ thống" (như các tab khác); mỗi lần ghi vào lưu vết hoạt động nếu bật.
- **Bảng lương:** ô trống như gốc (không sinh số theo mẫu); nếu nhập mẫu thì lưu nhưng bản mới **chưa dùng** (câu B4). **Hóa đơn nhà hàng:** hiện mẫu `(yy)(******)` chỉ đọc, nút "…" chưa mở (gốc dùng bộ đếm `TSOHOADON` theo cấu hình quay vòng riêng; chưa xem hộp của dòng này, câu B3).

### B.3 Ánh xạ chứng từ → nơi lưu mẫu (đối chiếu DB mẫu 29/11)
| Dòng tab | Nơi lưu | Mặc định gốc | Bản mới hiện |
|---|---|---|---|
| Báo giá | `STABLEDESC` `TBAOGIA` | `BG(yy)/(*****)` | đọc `NOTEMPLATE` |
| Đặt hàng | `STABLEDESC` `TDATHANG` | `DH(yy)/(*****)` | đọc `NOTEMPLATE` |
| Phiếu thu | `SFORM` "Phiếu thu" | `PT(yy)/(*****)` | đọc `NOTEMPLATE` |
| Phiếu chi | `SFORM` "Phiếu chi" | `PC(yy)/(*****)` | đọc `NOTEMPLATE` |
| Phiếu nhập kho | `SFORM` "Phiếu nhập kho" (dòng "Quản lý nhập kho" cũng `PN(yy)/(*****)`, hộp gốc **không** đổi dòng này) | `PN(yy)/(*****)` | **ghi cứng**, phải đọc |
| Phiếu xuất kho | `SFORM` "Phiếu xuất kho" | `PX(yy)/(*****)` | **ghi cứng**, phải đọc |
| Phiếu chuyển kho | `SFORM` "Phiếu chuyển kho" | `PCK(yy)/(*****)` | **ghi cứng**, phải đọc |
| Phiếu kiểm kê | `SFORM` "Phiếu kiểm kê" | `PKK(yy)/(*****)` | **ghi cứng**, phải đọc |
| Phiếu thu công nợ | `SFORM` "Phiếu thu công nợ" | `PTCN(yy)/(*****)` | kiểm khi làm (Voucher đang đọc `NOTEMPLATE`) |
| Hóa đơn nhà hàng | `SFORM` "Hóa đơn nhà hàng" | `(yy)(******)` | giữ cách sinh hiện có |
| Bảng lương | không có | trống | giữ cách đặt tên hiện có |

Ngoài tab (gốc không có dòng, cùng cột `STABLEDESC.NOTEMPLATE`): Tăng giảm điểm `TG(yy)/(*****)`, Thưởng phạt `TP(yy)/(*****)`. Bản mới cũng đọc `NOTEMPLATE` khi sinh số (hiện ghi cứng), không có chỗ sửa trong tab (như gốc).
Chọn đúng dòng `SFORM` theo `NAME` **và** `STATUS = 30` như `PhieuThuRepository` đang làm. Dòng thiếu hoặc `NOTEMPLATE` rỗng thì dùng mặc định ở bảng trên (không ném lỗi như hiện nay ở Đặt hàng/Phiếu thu).

### B.4 Cách làm (đề xuất, giữ ranh giới project)
- **Domain:** mở rộng `DocumentNumber`: phân tích mẫu một lần thành {tiền tố, N, hậu tố, cờ năm/tháng/ngày}; hàm kiểm tra mẫu (trả lý do lỗi cho hộp); hàm dựng số từ số thứ tự; dòng thông tin "Có … chuỗi từ … đến …". Thuần, không đụng DB, test được.
- **Data:** một `DocumentNumberRepository` (đọc/ghi `NOTEMPLATE` theo chứng từ; sinh số theo B.1 với bảng, cột số, cột ngày truyền vào, chạy trong giao dịch của nơi gọi). Mọi `GenerateNumberIn` hiện có gọi vào đây, bỏ các bản sao riêng.
- **Services/UI:** `ConfigViewModel` thêm nhóm Số phiếu; `ConfigDialog` thêm nhóm; hộp con là file mới (≤ 500 dòng, dùng design token và `ThemeManager`).
- Không đưa SQL vào View/ViewModel. Mẫu mặc định từng chứng từ ở một chỗ (bảng B.3), không rải trong các `*Constants`.

### B.5 Câu hỏi cho Chiến (đề xuất sẵn, chỉ cần "ok" hoặc sửa)
| # | Câu hỏi | Đề xuất |
|---|---|---|
| B2 | Hết số (ví dụ sau `99999`): gốc sinh `100000` rồi lặp, bản mới có chặn không? | Chặn, báo "Đã hết số của mẫu …" (số trùng trên chứng từ tiền/kho là lỗi nặng). |
| B3 | Hóa đơn nhà hàng: nút "…" của dòng này làm gì? | Chưa làm (giữ cách sinh số hiện có); mở lại khi có yêu cầu. |
| B4 | Bảng lương: người dùng nhập mẫu thì có áp dụng không? | Chưa áp dụng (gốc để trống, chưa xem chỗ dùng). |
| B5 | Sau khi đổi mẫu, có nhắc "phiếu cũ giữ nguyên số, phiếu mới bắt đầu lại từ 00001"? | Có, một dòng nhắc trong hộp (gốc không nhắc). |

### B.6 Tiêu chí selftest (phần B)
1. `DocumentNumber`: mỗi mẫu cho số đúng: `PT(yy)/(*****)`; `PTX(yyyy)(MM)-(***)`; `PNK(dd)(MM)(yy)-(****)`; `PCH-(yyyy)-(**)`; hậu tố (`A(**)B`); hai nhóm `(*)` (chỉ nhóm đầu); mẫu thiếu `(*)` hoặc 10 sao → báo lý do đúng chữ.
2. Quay vòng: mẫu có `(yy)`: phiếu ngày 31/12 và 1/1 năm sau cho `…00001` ở năm mới; có `(MM)`: quay vòng đầu tháng; có `(dd)`: đầu ngày; mẫu không có token ngày: đếm tiếp qua năm.
3. Dùng cột ngày của **phiếu** (lập phiếu ngày cũ vẫn lấy đúng dãy của năm đó), không phải ngày hiện tại.
4. Xóa phiếu cuối rồi sinh lại → trùng số vừa xóa (như gốc). Số cũ khác mẫu không làm tăng số mới.
5. Hết chỗ (99999 với 5 sao) → lỗi, không lưu phiếu (nếu duyệt B2).
6. Hộp: gõ từng mẫu, đọc dòng thông tin/lý do; "Ghi dữ liệu" khóa khi sai; ghi xong `NOTEMPLATE` đúng dòng (Phiếu nhập kho không đổi dòng "Quản lý nhập kho"), `TIMEMODIFIED` đổi, ô ở tab cập nhật; phiếu tạo ngay sau dùng mẫu mới. Đi qua sự kiện thật của control (`PerformClick`, gán `Text`), không gọi thẳng hàm.
7. Mọi chứng từ ở B.3 sinh số theo `NOTEMPLATE` đã sửa (không còn ghi cứng); dòng thiếu thì dùng mặc định.
8. Chạy trên bản chép `DATA.fdb` mẫu: 0 lỗi, DB gốc không đổi.

### Phụ lục B: bằng chứng từ app gốc (29/11)
- **Đã biết nơi lưu và cách đếm (29/11, đổi thử trên bản chép, so DB trước/sau, đọc `DbUtils.GenSoHoaDon` của `No1Lib.Sys.DLL`):**
  - **Lưu định dạng:** cột `NOTEMPLATE` (VARCHAR(36)), **không có bảng riêng, không có bộ đếm lưu**. Hộp Báo giá bấm "Ghi dữ liệu" chỉ đổi `STABLEDESC.NOTEMPLATE` của dòng `TBAOGIA` (`BG(yy)/(*****)` → `BGT(yy)/(*****)`) và `TIMEMODIFIED`; quét mọi cột chữ của DB: không chỗ nào khác chứa chuỗi mới. Dòng có sẵn: `STABLEDESC` = `TBAOGIA` `BG(yy)/(*****)`, `TDATHANG` `DH(yy)/(*****)`, `TTANGGIAMDIEM` `TG(yy)/(*****)`, `TTHUONGPHAT` `TP(yy)/(*****)`; `SFORM.NOTEMPLATE` = Phiếu thu `PT`, Phiếu chi `PC`, Phiếu nhập kho `PN` (cả "Quản lý nhập kho" lẫn "Phiếu nhập kho"), Phiếu xuất kho `PX`, Phiếu chuyển kho `PCK`, Phiếu thu công nợ `PTCN`, Phiếu kiểm kê `PKK` (đều `(yy)/(*****)`), Hóa đơn nhà hàng `(yy)(******)`. Bảng lương: không có.
  - **Cách đếm (không có bộ đếm):** mỗi lần sinh số, thay `(yy)`/`(yyyy)`/`(MM)`/`(dd)` theo **ngày của phiếu** (không phải ngày hiện tại), rồi `SELECT MAX(<cột số phiếu>) FROM <bảng phiếu> WHERE độ dài = độ dài mẫu − 2 AND bắt đầu bằng phần trước `(*` AND kết thúc bằng phần sau `*)` [AND năm/tháng/ngày của cột ngày = của phiếu, tùy mẫu có `(yy|yyyy)`, `(MM)`, `(dd)`]`; số mới = phần số của MAX + 1, đệm số 0 cho đủ N chữ số; chưa có phiếu nào khớp thì `00…01`. Hàm nhận thêm điều kiện `where` tùy chọn. Hai tham số bảng/cột do nơi gọi truyền (ví dụ `TDATHANG`, `NAME`, `NGAY`).
  - **Hệ quả:** chạy lại theo năm/tháng/ngày chỉ nhờ điều kiện ngày trong truy vấn, mẫu không có `(yy)`/`(MM)`/`(dd)` thì đếm tiếp mãi. Đổi mẫu giữa chừng: số cũ khác tiền tố nên không khớp, số mới bắt đầu lại từ `00001`, số cũ giữ nguyên (không trùng vì tiền tố khác; nếu đổi đúng về mẫu cũ thì đếm tiếp sau số lớn nhất). MAX so chuỗi trên các số đúng độ dài. Hết chỗ (ví dụ sau `99999`): số mới là `100000` (dài hơn mẫu), lần sau truy vấn bỏ nó vì lệch độ dài, MAX vẫn `99999` nên lại sinh `100000`: **trùng số** (suy ra từ mã, chưa thử). Mẫu không có `(*`…`*)` hoặc `(*` đứng sau `*)` hoặc ô sao trộn ký tự khác: hàm trả **chuỗi rỗng**. Có hook `No1System.RaiseOnCustomGenSoHoaDon` cho mã tùy biến sửa mẫu trước khi sinh.
  - **`TSOHOADON`/`STABLEDESC.GENNO` không liên quan:** `TSOHOADON` (rỗng, cột `NGAY`, `SO`) là bộ đếm số hóa đơn nhà hàng theo cấu hình "quay vòng" (`SoHoaDonQuayVong`: Ngày/Tháng/Năm/Không), xóa dòng cũ hơn 30 ngày; `GENNO` = 30 ở dòng Báo giá không đổi khi ghi.
  - **Thử hộp Phiếu thu (29/11, bản chép, đã trả lại):** Ghi `PTX(yyyy)(MM)-(***)` chỉ đổi `SFORM.NOTEMPLATE` của dòng "Phiếu thu" (+`TIMEMODIFIED`), xác nhận các chứng từ `SFORM` lưu cùng kiểu. Hộp **có kiểm tra khi gõ**: mẫu không có `(*)` (ví dụ `PT(yy)`) hoặc để trống: hiện "Mặt nạ cần phải chứa chuỗi biến đổi (*)" và **khóa "Ghi dữ liệu"**. Hai nhóm `A(**)B(**)`: được ghi, dòng thông tin chỉ tính nhóm đầu ("99 chuỗi từ A01B(**)"). Mười dấu sao: ô Mẫu bị thay bằng chữ "(*) có độ dài tối đa là 9" (nút Ghi vẫn sáng, không ghi thử). Dòng thông tin hiện nguyên token ngày: "Có 999 chuỗi từ PTX(yyyy)(MM)-001". Hộp Phiếu thu lúc mở có thể ô Mẫu trống nếu phím Space lọt vào ô (nhấn Space khi nút đã mở sẵn bằng click).
  - **Thử hộp Phiếu nhập kho (29/11, bản chép, đã trả lại):** mở đúng `PN(yy)/(*****)`; ghi `PNK(dd)(MM)(yy)-(****)` (dòng thông tin "Có 9999 chuỗi từ PNK(dd)(MM)(yy)-0001") chỉ đổi `SFORM` dòng **"Phiếu nhập kho"**; dòng **"Quản lý nhập kho"** (cũng `PN(yy)/(*****)`) **không đổi**. Hai dòng không đồng bộ: bản mới ghi/đọc đúng dòng "Phiếu nhập kho" (chưa kiểm dòng "Quản lý nhập kho" có dùng để sinh số không). Lưu ý kỹ thuật: chạy `isql` trực tiếp lên một bản chụp làm đổi băm của file (header), so băm nên chụp bản riêng cho mỗi lần.
  - **Thử hộp Phiếu chi (29/11, bản chép, đã trả lại, băm trùng bản chụp ngay trước):** mở đúng `PC(yy)/(*****)`; ghi `PCH-(yyyy)-(**)` ("Có 99 chuỗi từ PCH-(yyyy)-01 đến PCH-(yyyy)-99") chỉ đổi `SFORM` dòng "Phiếu chi" (một dòng duy nhất). Ký tự `-` và số sao 2 chấp nhận bình thường. Cách mở hộp: click nút "…" lấy focus, rồi Space.
  - **Chưa chắc / chưa thử:** hộp có chặn mẫu sai hay không (chỉ thử một mẫu đúng); mẫu 2 nhóm `(*)`; hộp của 10 chứng từ còn lại (suy ra cùng cú pháp nhờ cùng cột `NOTEMPLATE`); các chứng từ "Hóa đơn bán hàng" đọc `SFORM.NOTEMPLATE` nhưng chưa tìm chỗ sinh số hóa đơn bán hàng, có thể dùng `TSOHOADON`. Nút "…" ở hộp cấu hình phải nhấn Space (click chuột chỉ lấy focus).
- **Hộp "…" Phiếu thu, Phiếu chi, Phiếu nhập kho, ... có cùng cú pháp** (đã xem Báo giá; các hộp khác chưa mở, đề xuất giống).

## 4. Phần C: In danh sách (P3b) — CHƯA ĐỦ THÔNG TIN
- 3 mẫu lưới "Mẫu 80", "Mẫu A4 nằm ngang", "Mẫu A4 thẳng đứng" chính là mẫu mở được bằng Sửa mẫu ở phần A: **chỉ có tiêu đề (`[CompanyName]`, `[CompanyAddress]`, `[CompanyPhone]`, `[CompanyEmail]`, `[TIÊU ĐỀ BÁO CÁO]`, `[Tham số báo cáo]`) và chân chữ ký ("Trưởng phòng", "Người lập"), không có băng dữ liệu**; app gốc thêm bảng theo cột đã tích lúc chạy.
- **Chưa biết:** hộp "Cấu hình trang in" (tích cột, độ rộng cột, khổ giấy); nút hay menu nào mở (menu chuột phải "In danh sách").
- **Cần làm trước:** Chiến mở "In danh sách" ở Danh mục mặt hàng của app gốc, tôi chụp hộp cấu hình và trang xem trước.

## 5. Phần D: nhập Excel (P5) — CHƯA ĐỦ THÔNG TIN, tách spec riêng như đã duyệt
Ghi dữ liệu, có thể hỏng giá/kho. Chưa xem: Thêm nhanh, Cập nhật nhanh, Nhập Excel ở Danh mục mặt hàng; nhập Excel ở Đặt hàng. Biết từ mã gốc: mẫu xuất của "Tồn kho ban đầu" có cột "Mã sẵn có", "Mã hàng", "Tên hàng", "Tồn", "Giá vốn". Cần ảnh hộp chọn file, bước xem trước, cách báo dòng lỗi, ghi đè hay cộng dồn.

## 6. Phần E: Ctrl+P ở hộp sửa (P6) — CHƯA ĐỦ THÔNG TIN
Chưa xem app gốc in gì khi bấm Ctrl+P trong hộp sửa mặt hàng, bàn, khu vực. Giữ "chưa hỗ trợ" tới khi xem.

## 7. Thứ tự đề xuất
1. Chốt giấy phép FastReport Designer (điều kiện của phần A). Nếu được: duyệt phần A và làm ngay màn Mẫu hóa đơn + Sửa mẫu.
2. **Phần B đã đủ thông tin, chờ Chiến duyệt (câu B2 đến B5)**; phần C, D, E còn chờ Chiến mở app gốc giúp ở mục 9.
3. Khi duyệt: giao agy theo `workflow-agy.md`, mỗi phần một chức năng.

## 8. Tiêu chí selftest (phần A ở đây; phần B ở §3 mục B.6; phần khác bổ sung khi có thông tin)
1. Tab Mẫu hóa đơn khóa khi mở; sai mật khẩu không mở; đúng mật khẩu mở và hiện đủ 19 thư mục.
2. Chọn thư mục hiện đúng các mẫu `STEMPLATE` của thư mục đó; thư mục rỗng hiện danh sách rỗng.
3. Sửa mẫu mở tab với tên mẫu; "Cập nhật vào cơ sở dữ liệu" ghi `TEMPLATE` và mở lại thấy bản mới; Thoát khi chưa cập nhật thì hỏi.
4. Người không có quyền không thấy tab hoặc không sửa được; mật khẩu không xuất hiện ở log.
5. Mẫu đã sửa dùng được ở hộp "CHỌN MẪU IN".

## 9. Câu hỏi cho Chiến
| # | Câu hỏi | Đề xuất |
|---|---|---|
| A1 | Giấy phép FastReport có Designer nhúng không? (điều kiện của quyết định 19/11) | Kiểm DLL đã chép trước khi code; hỏi sếp nếu cần mua |
| A2 | Mật khẩu ban đầu của tab Mẫu hóa đơn | Chiến đặt khi triển khai; lưu băm; đổi được |
| B1 | (xong 29/11) Đổi thử định dạng Số phiếu trên bản chép app gốc | Đã làm, kết quả ở §3 |
| C1 | Mở "In danh sách" ở Danh mục mặt hàng | Chiến mở, tôi chụp |
| D1 | Xem nhập Excel (Thêm nhanh, Cập nhật nhanh) và Ctrl+P | Làm sau, cùng cách |
