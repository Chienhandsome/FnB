# Spec: AppFood, khung chung nhận đơn giao đồ ăn (GrabFood, ShopeeFood, Xanh SM Ngon, beFood)

- Trạng thái: **ĐÃ DUYỆT 06/12/2026; P1 đã code, chờ Chiến kiểm tay** (kết quả từng mục ở [`nghiem-thu.md`](nghiem-thu.md) §1; tóm tắt ở [`../../briefs/appfood.md`](../../briefs/appfood.md)).
- Chức năng ngoài app gốc (POS TAP không có AppFood). Thay mục "AppFood" đang mở tab trống ([`../appfood-hddt-tu-xa.md`](../appfood-hddt-tu-xa.md)).

## Bối cảnh

Quán bán qua 4 app giao đồ ăn. Sếp xác nhận (06/12/2026): chỉ quán đã đăng ký đối tác với hãng mới thêm được tài khoản vào phần mềm, nên khóa do từng quán nhập ở màn Cấu hình. Hiện nhân viên xem đơn trên từng app/máy tính bảng riêng rồi tự nhập lại vào POS. Các hãng chỉ mở API đơn hàng cho đối tác đã ký hợp đồng (cần tài khoản đối tác và khóa riêng), mà Chiến chưa có khóa và đang hỏi sếp. Vì vậy làm **khung dùng chung trước**, chưa nối hãng thật.

## Mục tiêu

1. Một màn AppFood gom đơn của cả 4 hãng: xem, lọc, đổi trạng thái, in chế biến.
2. Nhập tay đơn từ app hãng (nguồn "Thủ công") để dùng được ngay không cần khóa.
3. Lưu ánh xạ món POS với món trên từng hãng.
4. Lớp giao tiếp chung (`IAppFoodProvider`) và bộ giả lập, để sau chỉ thêm lớp cho từng hãng khi có khóa.
5. Không động tới tiền, kho, công nợ ở giai đoạn này.

## Phạm vi

- **Làm (P1):** file dữ liệu riêng, màn đơn, nhập tay đơn, ánh xạ món, cấu hình nền tảng (bật/tắt, chế độ), bộ giả lập đơn, lớp giao tiếp chung, in phiếu chế biến, nhật ký, sao lưu kèm file, quyền.
- **KHÔNG làm (P1):**
  - Kết nối thật với bất kỳ hãng nào (chờ khóa đối tác và quyết định của sếp).
  - Tạo bill `TDONHANG`, trừ kho, ghi tiền/quỹ, đối soát công nợ với hãng (xem [`nghiem-thu.md`](nghiem-thu.md) §4, câu hỏi Q3).
  - Đẩy thực đơn, giá, trạng thái hết món lên hãng.
  - Đổi cấu trúc `DATA.FDB`.
- **P2 (sau khi có khóa và Chiến chốt):** nối từng hãng thật; đồng bộ thực đơn/hết món; tạo bill từ đơn.

## Các file phần

| File | Nội dung |
|---|---|
| [`nghiep-vu.md`](nghiep-vu.md) | File dữ liệu, trạng thái đơn, ánh xạ món, lớp giao tiếp, nhập tay, quyền, sao lưu, bảo mật |
| [`giao-dien.md`](giao-dien.md) | Tab AppFood: lưới đơn, chi tiết, ánh xạ món, cấu hình, thông báo đơn mới |
| [`nghiem-thu.md`](nghiem-thu.md) | Acceptance criteria, kế hoạch implement, rủi ro, câu hỏi mở |
| [`shopeefood-doc-don.md`](shopeefood-doc-don.md) | P2a (đã duyệt, chưa code): nhúng trang quản lý ShopeeFood vào tab AppFood và đọc đơn về danh sách, không chính thức |
