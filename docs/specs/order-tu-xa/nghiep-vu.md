# Order từ xa: nghiệp vụ

Nguyên tắc chung: **mọi thao tác ghi dữ liệu gọi đúng hàm desktop đang dùng** (`TableService` và các lớp nó gọi), với
phiên (`UserSession`) của người đăng nhập trên điện thoại. Spec này chỉ quy định web app được gọi hàm nào, kiểm gì
thêm và báo gì. Công thức tiền, giá theo khu vực, khuyến mãi tự động, combo, âm kho, thuế theo nhóm: theo
[`su-dung-dich-vu.md`](../su-dung-dich-vu.md) và [`tram-che-bien/nghiep-vu.md`](../tram-che-bien/nghiep-vu.md), không ghi lại ở đây.

**Không chép các chỗ server gốc lệch desktop** (kho dòng combo con lấy kho mặc định, giảm giá nhóm không so KM tự động,
giờ không làm tròn, thanh toán không ghi `SOTT`, lấy và xóa mật khẩu wifi, đăng nhập chỉ bằng mã). Bill gọi từ điện thoại
và bill gọi ở quầy phải giống hệt nhau về số liệu.

## 1. Kết nối và đăng nhập

1. Máy quầy bật "Cho phép order từ xa" ở tab Từ xa → server chạy, tab hiện QR (nội dung QR: [ky-thuat-va-mang.md](ky-thuat-va-mang.md) §3).
2. Điện thoại quét QR → trình duyệt mở trang đăng nhập. QR mang **mã kết nối**; thiếu hoặc sai mã thì server trả trang
   "Mã kết nối không đúng. Mời bạn quét lại QR ở máy quầy." và không cho đăng nhập.
3. Đăng nhập bằng **tên đăng nhập + mật khẩu** qua `LoginService.Login` (cùng luật khóa/hết hạn/quyền "Đăng nhập" như desktop).
   Không có chế độ đăng nhập chỉ bằng mã.
4. Đăng nhập xong server cấp **phiên** (cookie). Phiên hết hạn khi: không thao tác **12 giờ**; nhân viên bấm Đăng xuất;
   máy quầy đổi mã kết nối hoặc tắt server; tài khoản bị khóa/đổi mật khẩu (kiểm ở mỗi lần đăng nhập lại, xem rủi ro R4).
5. Một tài khoản được đăng nhập trên nhiều thiết bị cùng lúc (như desktop nhiều máy trạm).

## 2. Quyền

Server kiểm quyền ở **mọi** lệnh, theo cùng mã chức năng desktop (`TableService.Can*`, `HasFunction`). Điện thoại chỉ ẩn
nút cho gọn; ẩn nút không thay cho kiểm ở server.

| Việc | Quyền (như desktop) |
|---|---|
| Xem sơ đồ bàn, gọi món, thêm dòng | đăng nhập được + quyền bán hàng của màn Sử dụng dịch vụ |
| Thấy giá, tổng tiền | `CanViewPrice` (`XemDonGiaTrongHoaDonBanHang`); không có thì giá và tổng hiện "—" |
| Giảm SL / xóa dòng | `CanReduceOrDelete`; sau khi đã gửi bếp còn theo `KhongDuocGiamDoSauKhiInPhaChe` và mật khẩu giảm đồ (§4) |
| Nhập giá mặt hàng mở | `CanEditUnitPrice` |
| Chuyển bàn / gộp bàn / chuyển món | `CanMoveTable` / `CanMergeTable` / `CanTransferItem` |
| Thanh toán | `CanPay` **và** `CanViewPrice` |

Khu vực: chỉ hiện khu vực tài khoản được phép (`PhanQuyenTruyCapTheoKhuVuc`, như `LoadAreas` desktop).
Desktop có chỗ hỏi "đăng nhập lại để dùng quyền người khác" (`NeedsReLogin`): trên điện thoại **không làm**, báo
"Tài khoản của bạn không có quyền <tên chức năng>." để nhân viên nhờ người có quyền.

## 3. Sơ đồ bàn và mở bàn

- Danh sách khu vực, bàn, trạng thái (trống / có khách / đã in tạm tính / đang bị giữ bởi ai) lấy từ `LoadAreas`, `LoadTables`.
  Điện thoại tự làm tươi **5 giây** một lần khi đang ở sơ đồ bàn.
- Chạm bàn trống: mở bàn qua `OpenTable` (số khách hỏi khi bật `NhapSoKhachKhiMoHoaDon`; bắt buộc nhân viên bán hàng thì
  lấy nhân viên gắn với tài khoản, tài khoản không gắn nhân viên thì hiện danh sách `LoadEmployees` để chọn).
  Bàn đang sửa chữa: hỏi xác nhận như desktop. Mở bàn từ phiếu đặt: **không làm** trên điện thoại.
- Chạm bàn có khách: vào bill của bàn (`SelectTable` → giữ bàn, §7).

## 4. Gọi món và sửa dòng

- Danh sách món theo nhóm (`LoadMenuGroups`, `LoadMenuItems`), có ô tìm không dấu theo mã/tên, ảnh món và ảnh nhóm.
  Món nguyên liệu không hiện (như desktop).
- Chạm món = `AddItem` với SL 1 (bật `NhapSoLuongKhiChonMatHang` thì hỏi SL trước). Gộp dòng, giá theo khu vực/giờ,
  khuyến mãi tự động, combo thường, chặn âm kho: do `AddItem` làm.
- Mặt hàng mở: hỏi tên + giá (cần quyền `CanEditUnitPrice`). **Combo mở: không làm**, báo "Món này chỉ gọi được tại quầy."
- Dòng: tăng (`IncreaseLineQty`), giảm (`ReduceLineQty`), đặt SL (`SetLineQty`), xóa (`DeleteLine`), ghi chú dòng
  (`LineNoteService`, có chọn ghi chú nhanh). Giảm/xóa cần mật khẩu giảm đồ (`TableService.ReducePassword`) thì điện thoại
  hỏi mật khẩu; lý do hủy món hỏi khi desktop hỏi.
- Mỗi dòng hiện trạng thái **"Chưa gửi bếp" / "Đã gửi bếp"** (so với số đã ghi in chế biến), để nhân viên biết còn món chờ gửi.
- Rời bill mà còn dòng chưa gửi bếp: hỏi "Còn <n> món chưa gửi bếp. Gửi luôn không?" [Gửi bếp] [Để sau] [Ở lại].

## 5. Gửi bếp

- Nút **Gửi bếp** = đúng việc F10 "In chế biến" ở desktop: lập kế hoạch in theo trạm (`BuildKitchenPrintPlan` với máy in
  của trạm, cấu hình chung), in ở **máy in nối với máy quầy chạy server**, rồi ghi phần đã in (`RecordKitchenPrintedBatch`).
- Chỉ gửi phần chưa in (tăng thêm). Không có gì để gửi: "Không có món nào mới để gửi bếp."
- Máy in của trạm lỗi/không có: báo đúng câu desktop đang báo, **không ghi** là đã gửi, dòng vẫn "Chưa gửi bếp".
- `TuDongInPhaCheSauKhiGoiMon = 30`: vẫn theo C4, chỉ gửi khi bấm (Q3, chốt 08/12).
- Bàn đã in tạm tính: gọi thêm/sửa món theo cấu hình desktop `ChoPhepThayDoiHoaDonSauKhiInTamTinh` (Q4, chốt 08/12).

## 6. Chuyển bàn, gộp bàn, chuyển món

Gọi `MoveTable`, `MergeTable`, `TransferItem` với cùng luật và câu báo desktop (bàn đích bị giữ, đã in tạm tính, tạm ứng,
tỉ lệ giảm khác nhau, bill từ đặt hàng…). Chọn bàn đích trên sơ đồ bàn thu nhỏ: chuyển chỉ cho chọn bàn trống, gộp và
chuyển món chỉ cho chọn bàn có khách. Hỏi xác nhận bằng đúng câu hỏi desktop trước khi làm.

Bill có các phần ngoài phạm vi (giảm giá sửa tay, thuế, khách hàng…) **vẫn gọi món, chuyển, gộp bình thường** trên điện
thoại; chỉ không sửa được các phần đó.

## 7. Khóa bàn (C5)

- Vào bill trên điện thoại = `SelectTable` giữ bàn với tài khoản điện thoại (`TAIKHOANGIU`, `GIULUC`, `IPCONGTAC` = IP
  điện thoại). Trong lúc mở bill, điện thoại gọi gia hạn (`RenewLock`) **30 giây** một lần.
- Rời bill, thanh toán xong, đăng xuất: `UnlockTable`. Điện thoại mất mạng/tắt màn hình: hết 120 giây thì bàn tự nhả
  (luật sẵn có).
- Bàn đang bị giữ bởi người khác: báo "<BÀN> NÀY ĐANG ĐƯỢC THAO TÁC BỞI: <tài khoản>" và không vào được (như desktop).
- Mọi lệnh ghi đều kiểm lại khóa và trạng thái `DATHANHTOAN` ở server (P1 của `su-dung-dich-vu.md`): bill vừa thanh toán ở
  quầy thì điện thoại nhận "Hóa đơn này đã thanh toán, không thể thay đổi" và quay về sơ đồ bàn.

## 8. Thanh toán (tiền mặt, chuyển khoản)

Gọi `PreparePayment` rồi `ExecutePayment` (cùng `FundRules.SettlePayment`, quỹ theo `quy-tien.md`). Điện thoại chỉ có:
**Tiền mặt khách đưa**, **Chuyển khoản** + **Tài khoản nhận** (bắt buộc khi chuyển khoản > 0), ô **In hóa đơn** (mặc định
theo `BatBuocInKhiThanhToan`, bật cờ này thì không bỏ được). Các ô khác của `PaymentRequest` = 0 / rỗng.

- Hiện: Tổng cộng, Đặt trước / tạm ứng (nếu có), Số phải trả, Khách đưa, Chuyển khoản, Trả lại.
- Phải trả đủ: `tiền mặt + chuyển khoản ≥ số phải trả`. Thiếu thì báo "Khách trả thiếu <n>. Ghi nợ chỉ làm tại quầy." (v1 không nợ).
- Trả lại và chuyển khoản dư: theo `su-dung-dich-vu.md` §3.7.1. Ví dụ bill 480.000: khách đưa 500.000 tiền mặt → trả lại
  20.000; chuyển khoản 500.000 → `CHUYENKHOAN = 500.000`, `TIENMAT = −20.000`, trả lại 20.000 tiền mặt.
- **Chuyển khoản không tự đối soát ngân hàng:** nhân viên xác nhận đã thấy tiền về rồi mới bấm Thanh toán (như desktop).
  Có hiện mã VietQR cho khách quét (Q1, chốt 08/12, chi tiết [nghiem-thu.md](nghiem-thu.md)).
- Gặp các trường hợp sau thì **không cho thanh toán trên điện thoại**, báo "Hóa đơn này cần thanh toán tại quầy (<lý do>).":
  bill thuộc nhóm thanh toán chung (`NHOMGUID`); đặt trước dư (cần phiếu chi trả lại); bill ngày cũ cần xác nhận chuyển
  ngày (`NeedsDateTransferConfirmation`); kiểm soát order bật (`BatChucNangKiemSoatOrder = 30`, cần nhập số order).
- In hóa đơn: in ở máy in hóa đơn của máy quầy (cùng mẫu, cùng cách desktop). In lỗi thì bill vẫn đã thanh toán, điện thoại
  báo "Đã thanh toán nhưng in hóa đơn lỗi: <lỗi>".
- HĐĐT tự động khi thanh toán (`CACHXUATHOADON = TuDongKhiThanhToan`): chạy như desktop vì nằm trong luồng thanh toán chung.

## 9. Đồng bộ với máy quầy (C5)

- Server chạy trong cùng tiến trình app desktop nên mỗi lệnh ghi thành công phát một sự kiện trong app ("bàn X đổi").
  Sơ đồ bàn và bill đang mở trên desktop **tự nạp lại** bàn đó (không nạp lại cả màn). Desktop không giữ bàn đó thì
  không có xung đột; desktop đang giữ thì điện thoại đã bị chặn ở §7.
- Thay đổi từ máy trạm desktop khác (nhiều máy trạm) điện thoại thấy qua làm tươi 5 giây.

## 10. Lưu vết

Mọi thao tác từ điện thoại ghi lưu vết hoạt động như desktop ([`luu-vet-hoat-dong.md`](../luu-vet-hoat-dong.md)), tài khoản là
người đăng nhập trên điện thoại, phần máy ghi **"Từ xa: <IP điện thoại>"** để phân biệt với máy quầy.
