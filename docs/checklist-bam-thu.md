# Checklist bấm thử theo luồng

Lập 03/12/2026 từ `specs/QUEUE.md`. Làm trên **bản sao CSDL**, theo thứ tự từ trên xuống: mục sau dùng dữ liệu của mục trước. Đạt thì tích và đóng issue; lỗi thì ghi vào issue.

## 1. Chuẩn bị: danh mục nền
- [ ] Danh mục kho hàng (`b4bb293`, #40): thêm/sửa/xóa, trùng tên, xóa kho còn tham chiếu, cờ âm kho, quyền Thủ kho
- [ ] Danh mục nhà cung cấp (`0228433`, #41): cây nhóm, thêm/sửa/xóa NCC và nhóm, xóa còn tham chiếu, quyền Thủ kho
- [ ] Danh mục khách hàng (`018ba78`, #33): thêm/sửa/xóa khách và nhóm, trùng Mã/Tên, xóa nhóm có nhóm con, Ctrl+K, xuất Excel
- [ ] Nhân sự P1 (`708952b`, #59): Danh mục nhân viên và ca làm việc: cách tính lương, ẩn/hiện theo máy chấm công, trùng tên, chặn xóa khi còn tham chiếu
- [ ] Danh mục cửa hàng (`37211bd`, #58): thêm/sửa/xóa, trùng mã tên, chặn xóa khi còn tham chiếu và cửa hàng cuối, hiện menu theo NhieuCuaHang
- [ ] Mục nhỏ P-A (`cfff63f`, #63): Thông báo sửa chữa (bàn hiện Sửa chữa) và Danh mục mật khẩu wifi (cây nhóm); chưa gán wifi lên hóa đơn
- [ ] Danh mục đợt khuyến mại P1 (`902060b`, #52): thêm/sửa/xóa đợt theo loại, chặn đợt trùng, trạng thái; P2 áp dụng khi bán chưa làm
- [ ] Danh mục voucher (`fc50402`, #51): cây nhóm, thêm/sửa/xóa, đã dùng, thanh toán bằng voucher (chưa tới ngày phát hành, quá hạn, bill hủy, đã dùng)
- [ ] Danh mục thẻ trả trước (`63df5fb`, #66): cây nhóm thẻ, Nạp tiền/Chi trả qua phiếu thu chi gắn thẻ, Tổng nạp/Sử dụng/Còn lại một công thức, chặn số dư âm
- [ ] Tồn kho ban đầu (`1b6998a`, #55): nhập tồn đầu và giá vốn, một phiếu mỗi kho, chặn âm, tự tính giá vốn
- [ ] Công nợ ban đầu (`a66609e`, #56): nợ đầu khách và nhà cung cấp, hiện đúng ở Công nợ, thu nợ theo đơn vào nợ đầu, chặn giảm dưới số đã thu

## 2. Kho
- [ ] Nhập hàng vào kho (`cedccd2`, #43): thêm/sửa/xóa phiếu, ĐVT chẵn, công thức tổng, chặn âm kho, lưới
- [ ] Xuất khác và Chuyển kho (`477c605`, #44): xuất vượt tồn, chuyển ĐVT chẵn, dòng đối ứng, sửa/xóa gây âm kho
- [ ] Kiểm kê kho (`dd98a2f`, #48): chênh lệch, tồn khớp sau kiểm kê (cả 2 ĐVT), tồn đổi giữa chừng, sửa/xóa gây âm kho, chưa kiểm kê
- [ ] Tồn kho (`476c3ac`, #45): lọc, tồn 2 ĐVT, tô màu, đối chiếu số tồn với các phiếu, ẩn giá, xuất Excel
- [ ] Mục nhỏ P-B (`8d26868`, #64): Tồn nhiều kho: tất cả các kho, bảng chi tiết theo kho, Tồn kho thường không đổi
- [ ] Tính lại giá vốn (`3f5c6ce`, #49): bấm Tính lại, chạy hai lần liền, quyền, cấu hình tự động sau phiếu nhập, đối chiếu giá vốn với app gốc
- [ ] Xuất lại định lượng (`bf9dd5a`, #57): bắt buộc khoảng ngày, Xem trước, gõ XACNHAN, xóa và sinh lại dòng xuất nguyên liệu của hóa đơn đã thanh toán, báo tồn âm, tính lại giá vốn
- [ ] Giá vốn / Xuất lại định lượng — xem issue #70 (mật khẩu chính mình, hộp Có/Không, dòng tồn âm; thử tài khoản không phải admin có quyền Sửa; chưa kiểm 125% DPI)

## 3. Bán hàng
- [ ] Sử dụng dịch vụ patch (a) (`91a57c7`, #34): mở bàn, gọi món, giảm/xóa/sửa dòng, tổng tiền, combo, chặn âm kho; thanh toán chưa có
- [ ] Sử dụng dịch vụ patch (b) (`56f2036`, #35): thanh toán tiền mặt/thẻ/CK/voucher/thẻ trả trước/điểm/đặt trước, nợ khách, thanh toán chung, trừ kho, phiếu chi trả cọc dư
- [ ] Sử dụng dịch vụ patch (c) (`35c0878`, #36): chuyển bàn, gộp bàn, chuyển mặt hàng, hủy bill
- [ ] Sử dụng dịch vụ patch (d) (`ac6c750`, #37): in hóa đơn, in tạm tính, in lại, in bếp (xem trước, máy in tem/hóa đơn khi có máy)
- [ ] Wifi trên hóa đơn (`f6c691d`) + Máy in hóa đơn theo khu vực (`a0dd18e`), #67: wifi xoay vòng khi thanh toán, hộp chọn máy in cho từng khu vực (tệp cục bộ), ẩn menu Gửi tin nhắn
- [ ] Khuyến mại P2 (`13d858e`, #53): áp dụng khi bán: các loại giảm, Mua x tặng y, tặng theo trị giá, giữ giảm tay lớn hơn, bill đã thanh toán không đổi, in hóa đơn có dòng tặng
- [ ] Quản lý bán hàng + Điều chỉnh hóa đơn (`92f92de`, #38): sửa bill đã thanh toán và kiểm Tồn quỹ/kho/công nợ, trả đồ, hủy phiếu
- [ ] Kiểm soát order (`e750244`, #65): đối chiếu số order giấy với hóa đơn theo ngày: đã dùng, viết sai, trùng, thiếu, tóm tắt, xuất Excel
- [ ] Khách hàng thân thiết (`911b294`, #54): lưới điểm, tab hóa đơn, tặng/giảm điểm, chặn giảm vượt, tự nâng nhóm, xuất Excel
- [ ] Danh mục hóa đơn hủy — xem issue #7 (chưa kiểm 125% DPI)

## 4. Đặt hàng, báo giá
- [ ] Khách đặt hàng, số lượng 2 đơn vị tính: xem issue #23 (thử cả ở Theo dõi đặt phòng)
- [ ] Khách đặt hàng, chặn SL 0, gộp dòng, nhập số trên lưới: xem issue #24 (gõ bàn phím thật, thử cả Theo dõi đặt phòng)
- [ ] In P2, Báo giá và Khách đặt hàng (`29fdaa8`, #30): Lưu & In, Lưu & Xem in, hộp IN BÁO CÁO, nút In ở danh sách; in thật; xem phiếu in có "đồng chẵn" hai lần không
- [ ] Báo giá bán hàng — xem issue #18 (menu ẩn nên không mở được từ menu; thử số lượng 2 đơn vị tính, nhập Excel; chưa kiểm 125% DPI)

## 5. Quỹ, công nợ
- [ ] Quỹ (`66e5b4c`, #39): tạo/sửa/xóa phiếu thu chi, chi vượt quỹ, danh mục lý do và tài khoản, hủy bill có cọc bị chặn, Lưu & In khi đã lưu
- [ ] Công nợ KH, NCC, thu nợ theo đơn (`eafcc4e`, #46): công thức nợ, thu nợ nhiều đơn, thu quá nợ một đơn, chi trả NCC, đối chiếu "Nợ cũ" ở Sử dụng dịch vụ

## 6. Nhân sự
- [ ] Nhân sự P2 (`4f40fbd`, #60): Thưởng phạt (số phiếu TP, giới hạn tháng) và Tạm ứng lương (phiếu chi LATAMUNG=30, quỹ giảm, chi vượt quỹ như phiếu chi)
- [ ] Nhân sự P3a (`7d7653e`, #61): bảng lương, Tính lương, Chấm công (lưới ca × ngày, 3 cách tính, chế độ Chấm công không ghi tiền); chưa có Chi lương
- [ ] Nhân sự P3b (`ba293bd`, #62): Chi lương: lưới thực nhận/đã chi/còn lại, phiếu chi có TBANGLUONGID, chi từng phần, sửa/xóa trả quỹ

## 7. Báo cáo, in, xuất file
- [ ] Thống kê mặt hàng bán — xem issue #9 (đối chiếu số với app gốc; chưa kiểm 125% DPI)
- [ ] Thống kê doanh thu — xem issue #12; số đã khớp app gốc (spec §6.1); chưa kiểm 125% DPI
- [ ] Chi tiết hoạt động ngày — xem issue #13 (thử cuộn bằng chuột/chạm, chuyển tab rồi quay lại, đối chiếu số khi có phiếu nhập; chưa kiểm 125% DPI)
- [ ] Tổng hợp kết quả kinh doanh — xem issue #15 (chưa đối chiếu số với app gốc; chưa kiểm 125% DPI)
- [ ] In P0, Thống kê mặt hàng bán: xem issue #27 (xem trước, xuất Excel và PDF rồi mở, in thật A4 và 80mm; mở lướt các màn khác)
- [ ] In P1b, Chi tiết hoạt động ngày và KQKD xem nhúng (`2be56da`, #29): mở hai màn, đổi lọc, F5, thanh công cụ FastReport (in, lưu PDF/Excel), đổi theme
- [ ] In P3a, xuất Excel lưới (`f9874e2`, #31): bấm 5 chỗ Excel, mở file bằng Excel, xem có trang "Evaluation Warning" không
- [ ] In P4, mã vạch (`bdbf7b0`, #32): chọn mặt hàng, In mã vạch, Thêm, đổi số lượng, In, chọn mẫu, xem trước; in tem thật
- [ ] In P1a, Thống kê doanh thu (`100513f`): xem trước đủ 4 mẫu, xuất Excel và PDF rồi mở, in thật A4 và 80mm (#28)

## 8. Hệ thống, nhập liệu
- [ ] Số phiếu — xem issue #68 (đổi mẫu từng chứng từ rồi tạo phiếu; thu công nợ PTCN; phiếu ngày khác năm; chưa kiểm 125% DPI)
- [ ] Menu Hệ thống — xem issue #69 (Tạo mới/Sao lưu/Phục hồi CSDL trên bản sao, đích mới và đích đã có; Đăng xuất Enter = Yes; chưa kiểm 125% DPI)
- [ ] Lưu vết hoạt động — xem issue #6 (điểm cần chốt: lọc tài khoản theo tên đăng nhập; cột rộng phải cuộn ngang)
- [ ] Nhập số patch 1 (ô ngoài lưới): xem issue #25 (bấm chuột/chạm vào ô có số lớn, thử từng màn)
- [ ] Nhập số patch 2 (4 lưới): xem issue #26 (gõ bàn phím thật, Ctrl+V, dấu cách ở Ghi chú Báo giá, sửa định lượng rồi Lưu)

## 9. Làm sau 27/11, chưa có trong `QUEUE.md`
- [ ] Ghi chú nhanh (#75): gõ, định dạng, chuyển trang, đóng mở lại, xóa
- [ ] Khách đặt hàng, Nhập từ excel với file thật (#76)
- [ ] Danh mục mặt hàng, Thêm excel: xuất mẫu, điền, nhập, dòng lỗi, nhóm mới (#77)
- [ ] Menu Báo cáo (#71 đến #74 và brief `bao-cao-b4` đến `b7`): mở từng nhóm, lọc, xem trước, đối chiếu số
- [ ] Cấu hình, tab Mẫu hóa đơn: mở khóa, chọn mẫu, sửa mẫu rồi in
- [ ] Tab dưới, cây bên trái, ô lọc: `specs/tab-duoi-cay-trai/nghiem-thu.md` §1
- [ ] Thanh công cụ tùy chỉnh, tự nạp lại khi quay lại tab, hộp Đăng ký và Thông tin, AppFood và HĐĐT (giao diện)
