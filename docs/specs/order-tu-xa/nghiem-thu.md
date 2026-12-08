# Order từ xa: nghiệm thu, kế hoạch, rủi ro

## Acceptance criteria

Kết nối, đăng nhập, bảo mật
- [ ] Tab Từ xa: bật server → trạng thái "Đang chạy", QR hiện đúng `http://<IP chọn>:<cổng>/?k=<mã>`; tắt → điện thoại báo mất kết nối.
- [ ] Chưa cài đặt mạng mà bật: báo câu §6 ky-thuat-va-mang. Bấm Cài đặt mạng (UAC) xong bật được; điện thoại khác máy vào được.
- [ ] Mở địa chỉ không có hoặc sai `k`: trang "Mã kết nối không đúng…", không có ô đăng nhập.
- [ ] Đăng nhập sai mật khẩu báo lỗi; sai 5 lần một IP bị khóa 5 phút. Tài khoản không có quyền Đăng nhập không vào được.
- [ ] Gọi thẳng một lệnh ghi (ví dụ bằng công cụ gửi request) không có cookie phiên: bị từ chối, DB không đổi.
- [ ] Đổi mã kết nối: điện thoại đang dùng bị đưa về trang "quét lại QR". Nút Ngắt trên lưới thiết bị: điện thoại đó phải đăng nhập lại.
- [ ] Không lệnh nào trả mật khẩu, mật khẩu giảm đồ hay giá khi không có quyền xem giá (xem nội dung JSON).

Gọi món, gửi bếp
- [ ] Cùng một bàn, gọi cùng danh sách món trên điện thoại và trên desktop (bill khác): hai bill có **cùng** đơn giá, giảm KM tự động,
      thành tiền, thuế, tổng cộng, dòng combo con, kho dòng, giá vốn (so từng cột `TDONHANGCHITIET`, `TDONHANG`).
- [ ] Món bị chặn âm kho: điện thoại báo đúng câu desktop, dòng không được thêm.
- [ ] Giảm/xóa món đã gửi bếp khi `KhongDuocGiamDoSauKhiInPhaChe = 30`: chặn; khi cần mật khẩu giảm đồ: nhập đúng thì được, sai thì không.
- [ ] Gửi bếp: món nhóm gán trạm A ra máy in trạm A, trạm B ra B, nhóm không gán trạm không in; bấm lại chỉ in món mới thêm.
- [ ] Máy in trạm không có: báo lỗi, dòng vẫn "Chưa gửi bếp", bấm lại sau khi sửa máy in thì in đủ.
- [ ] Rời bill còn món chưa gửi: có câu hỏi §4 nghiep-vu.
- [ ] Mất mạng lúc bấm thêm món rồi nối lại: món chỉ được thêm một lần.

Khóa bàn, đồng bộ
- [ ] Điện thoại đang mở bill bàn 5: desktop chọn bàn 5 báo "… ĐANG ĐƯỢC THAO TÁC BỞI: <tài khoản điện thoại>" và ngược lại.
- [ ] Điện thoại tắt màn hình khi đang mở bill: sau ≤ 120 giây desktop vào được bàn đó.
- [ ] Điện thoại thêm món: sơ đồ bàn desktop đổi trạng thái/tổng của bàn đó trong ≤ 2 giây, không nạp lại cả màn.
- [ ] Desktop thanh toán bàn mà điện thoại còn hiện bill cũ (sau khi khóa hết hạn): lệnh tiếp theo trên điện thoại báo
      "Hóa đơn này đã thanh toán, không thể thay đổi", DB không đổi.

Chuyển / gộp / chuyển món
- [ ] Ba thao tác cho kết quả DB giống desktop với cùng dữ liệu; các câu chặn của desktop (bàn đích bị giữ, tạm ứng, giảm giá khác…) hiện y nguyên.
- [ ] Tài khoản không có quyền Gộp bàn: không thấy mục; gọi thẳng lệnh vẫn bị server từ chối.

Thanh toán
- [ ] Bill 480.000, tiền mặt 500.000: `TIENMAT = 480.000`, `TRALAI = 20.000`, `DATHANHTOAN = 30`, `SOTT` tăng, bàn về trống, quỹ Tiền mặt +480.000.
- [ ] Bill 480.000, chuyển khoản 500.000, tài khoản X: `CHUYENKHOAN = 500.000`, `TIENMAT = −20.000`, `DTAIKHOANNGANHANGID = X`; quỹ Tài khoản X +500.000, Tiền mặt −20.000.
- [ ] Chuyển khoản > 0 chưa chọn tài khoản: không cho bấm. Trả thiếu: báo câu §8 nghiep-vu, DB không đổi.
- [ ] Bill thuộc nhóm thanh toán chung / đặt trước dư / ngày cũ / kiểm soát order bật: báo "cần thanh toán tại quầy (<lý do>)".
- [ ] Bấm Thanh toán hai lần (mạng chậm): chỉ một lần ghi, quỹ cộng một lần.
- [ ] Không có quyền Thanh toán hoặc không có quyền xem giá: không thấy mục Thanh toán; gọi thẳng bị từ chối.
- [ ] Xuất vật tư (định lượng) sau thanh toán giống desktop.

Giao diện, mạng
- [ ] Điện thoại dọc 375 px và iPad ngang: dùng hết các màn không phải zoom; nút ≥ 44 px.
- [ ] 20 thiết bị cùng làm tươi sơ đồ bàn: desktop vẫn mượt (không đơ khi thao tác), lệnh ghi phản hồi < 1 giây trong LAN.
- [ ] Nút Kiểm tra báo đúng khi tường lửa chặn và khi mở.
- [ ] Mỗi thao tác từ xa có dòng lưu vết với máy "Từ xa: <IP>".
- [ ] Build đạt; `tools/check/Test-Rules.ps1` ĐẠT (file `.cs` mới ≤ 500 dòng, không SQL trong lớp server/UI).

## Kế hoạch implement (chia 3 đợt)

1. **Đợt 1 — khung + đọc:** `RemoteOrderSettings` (file `remote-order.dat`), `RemoteServer` (HttpListener, định tuyến, phiên,
   mã kết nối, chống gửi trùng, khóa IP), tab Từ xa (bật/tắt, QR, IP, Cài đặt mạng, Kiểm tra, thiết bị), web app: đăng nhập,
   sơ đồ bàn (chỉ xem), `/theme.css`. Kiểm: kết nối, đăng nhập, bảo mật.
2. **Đợt 2 — order:** mở bàn, giữ/gia hạn/nhả bàn, thực đơn + ảnh, thêm/sửa/xóa dòng, ghi chú, mật khẩu giảm đồ, Gửi bếp,
   chuyển/gộp/chuyển món, sự kiện làm tươi desktop, lưu vết. Ghi bảng lệnh ↔ hàm service vào brief.
3. **Đợt 3 — thanh toán:** màn thanh toán, các trường hợp "tại quầy", in hóa đơn ở máy quầy, chống thanh toán trùng.

Module chạm tới: `Kazuko_FnB.Services/Remote/*` (mới), `Kazuko_FnB.UI/Remote/*` + resource web (mới), tab Từ xa thay placeholder,
sơ đồ bàn Sử dụng dịch vụ (nhận sự kiện làm tươi một bàn), hộp đóng app (thu xuống khay). Có thể cần tách thêm hàm
trong `TableService` nếu hàm hiện tại dính hộp thoại UI — chỉ tách, không đổi luật. Không migration DB.
Thư viện QR: cần một thư viện sinh QR chạy được trên net48 (ví dụ QRCoder, giấy phép MIT) hoặc tự viết; chốt khi làm đợt 1.

## Rủi ro

- **R1** Firebird 2.5 Embedded nhiều kết nối đồng thời trong một tiến trình (luồng UI + luồng server): cần đo; nếu lỗi khóa
  thì xếp hàng lệnh ghi của server qua một luồng duy nhất.
- **R2** Một số hàm `TableService` có thể giả định đang chạy trên luồng UI hoặc đọc `AppSession.Current` thay vì phiên truyền vào
  → phải rà từng hàm được gọi; sai thì bill ghi dưới tên người đang đăng nhập ở máy quầy.
- **R3** HTTP không mã hóa (§4 ky-thuat-va-mang).
- **R4** Tài khoản bị khóa / đổi mật khẩu giữa phiên: v1 kiểm lại trạng thái tài khoản mỗi 5 phút trong phiên.
- **R5** Máy quầy ngủ / tắt màn hình tiết kiệm điện thì server ngừng: hướng dẫn cài đặt tắt chế độ ngủ.
- **R6** iOS Safari có thể chặn rung và giữ cookie khác Android: kiểm trên iPhone/iPad thật.

## Câu hỏi đã chốt (Chiến duyệt theo đề xuất 08/12/2026)

| # | Câu hỏi | Chốt |
|---|---|---|
| Q1 | Màn thanh toán có hiện **mã QR chuyển khoản** (VietQR, sinh tại chỗ không cần internet, có sẵn số tiền + số bill) cho khách quét? Cần thêm mã ngân hàng cho từng tài khoản nhận (lưu file riêng, không đổi DB). | **Có**, làm ở đợt 3 |
| Q2 | Chấp nhận HTTP không mã hóa trong mạng nội bộ? | **Chấp nhận**, kèm hướng dẫn tách Wi-Fi khách |
| Q3 | `TuDongInPhaCheSauKhiGoiMon = 30` có làm điện thoại tự gửi bếp không, hay luôn bấm Gửi bếp (C4)? | **Luôn bấm Gửi bếp** |
| Q4 | Bàn **đã in tạm tính** có cho gọi thêm món trên điện thoại không? | **Theo cấu hình desktop** `ChoPhepThayDoiHoaDonSauKhiInTamTinh` |
| Q5 | Phiên hết hạn sau bao lâu không thao tác? | **12 giờ** |
| Q6 | Ai được bật/tắt server, đổi mã kết nối? | **Admin và người có quyền Cấu hình hệ thống** |

Q1 thêm vào đợt 3: mỗi tài khoản nhận có thêm "mã ngân hàng" (BIN) lưu ở file cấu hình riêng cạnh `DATA.FDB`, sửa ở
tab Từ xa; tài khoản chưa có mã thì màn thanh toán chỉ hiện số tài khoản dạng chữ. QR chứa số tiền còn phải chuyển và
nội dung "<số bill>". Nhân viên vẫn tự xác nhận tiền về (không đối soát tự động).
- [ ] Tài khoản nhận có mã ngân hàng: màn thanh toán hiện VietQR đúng số tiền chuyển khoản và số bill; app ngân hàng quét ra đúng người nhận, số tiền.
