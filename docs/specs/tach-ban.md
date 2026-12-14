# Spec: Tách bàn (khách muốn ra bàn riêng)

- Trạng thái: **CHỜ CHIẾN DUYỆT**. Chiến chốt hướng 14/12/2026. Base `b227e5a`.
- Loại: **nặng** (tiền bill, kho in bếp). Viết test trước cho phần tính tiền (§4).
- Tham chiếu: khám phá KZPOS [`../reference/tach-bill-kzpos-14-12.md`](../reference/tach-bill-kzpos-14-12.md) (Chiến cung cấp). App gốc POS TAP: nút "Tách bàn" là stub rỗng (`pos-tap-nghiep-vu-ban-khu-vuc.md` dòng 50) → đây là thiết kế mới, ghi vào `docs/khac-app-goc.md`.

## 1. Mô hình
- Như KZPOS: **chuyển dòng món sang bill gắn bàn đích**, không chia tiền, không bill không bàn. Bán lẻ không bàn: không thuộc spec này.
- Xây trên **Chuyển mặt hàng** đã có (`TableService.TransferItem.cs`, `ServiceOrderView.Transfer.cs` nút "Chuyển món", quyền `ChuyenMatHangSangHoaDonKhac`). Chuyển mặt hàng hiện làm **một dòng một lần**, **bàn đích phải đang có bill**. Tách bàn bổ sung: nhiều dòng một lần, bàn đích trống được.

## 2. Giao diện
- Nút **"Tách bàn"** ở thanh nút hóa đơn màn Sử dụng dịch vụ (cạnh Chuyển bàn/Gộp bàn/Chuyển món) và màn cảm ứng nếu có chỗ (`Touch/TouchOrderForm.TransferPay.cs`).
- Bước 1: chọn bàn đích trên sơ đồ bàn (dùng hộp chọn bàn của chuyển/gộp; bàn nguồn đánh dấu, không chọn được). Bàn trống hay có khách đều chọn được.
- Bước 2: hộp **Tách món**: mỗi dòng của bill nguồn một hàng: Tên món, Đơn giá, nút **−/+** và ô số "SL tách / SL dòng" (vd `0 / 3`), Thành tiền tách. Dưới cùng: **Tổng tiền hàng tách** và **Tổng còn lại ở bàn gốc** (tiền hàng, chưa tính giảm bill/VAT; ghi chú nhỏ "Giảm giá cả hóa đơn ở lại bàn gốc"). Nút "Tách hết" (đặt mọi dòng về tối đa), Hủy, Xác nhận. Xác nhận khi tổng SL tách = 0 thì bị khóa.
- Dòng không tách được hiện mờ kèm lý do ngắn (tooltip): dòng con combo (đi theo dòng cha), dòng hàng tặng khuyến mại, dòng trả đồ âm (cùng luật `TransferItem` hiện có). SL lẻ (ĐVT có thập phân): ô số nhập được thập phân.

## 3. Luật (Chiến chốt 14/12)
| Điểm | Luật |
|---|---|
| Bàn đích có bill | Món cộng vào bill đích như Chuyển mặt hàng (dòng mới, giữ đơn giá, % giảm dòng, ghi chú, giá vốn, ĐVT) |
| Bàn đích trống | Mở **bill mới** trên bàn đích (đúng đường mở bàn hiện có: số bill, giữ bàn, ngày giao dịch). Chép từ bill gốc: khách hàng, nhân viên bán hàng, số khách = để mặc định. Món **giữ đơn giá dòng gốc** (không tính lại theo bảng giá khu vực đích) |
| Giảm giá dòng | Đi theo dòng; giảm % thì tự đúng theo SL. Giảm **tiền** trên dòng (nếu có loại này): chia theo tỉ lệ SL tách, phần lẻ ở lại dòng gốc, **không nhân đôi** (lỗi đã thấy ở KZPOS) |
| Giảm giá cả hóa đơn | **Ở lại bill gốc**; bill tách không có giảm bill. Giảm % bill gốc tự tính lại trên tiền còn lại; giảm tiền cố định giữ nguyên nhưng không vượt tiền hàng còn lại (vượt thì chặn, báo) |
| Phí dịch vụ, VAT | Bill tách lấy cùng **% phí dịch vụ và thuế suất** của bill gốc, tính lại trên tiền của mình (OrderCalculator) |
| Khuyến mại | Tính lại cả hai bill sau khi tách theo luật hiện hành (tính KM mỗi lần sửa bill) |
| Tạm ứng (cọc) | **Ở lại bill gốc**. Cho tách một phần; **chặn tách hết** khi bill gốc còn tạm ứng ("Bàn có tạm ứng, phải còn ít nhất một món ở bàn gốc") |
| Tách hết món | **Cho phép**, bàn gốc về trống. Đích trống → thực hiện như **Chuyển bàn** (bill giữ mã, giảm bill đi theo; Chiến chốt 14/12); đích có khách → như **Gộp bàn**. Dùng lại luật và chặn của hai hàm đó |
| Bill đã thanh toán / đã in tạm tính / nhóm thanh toán chung (`NHOMGUID`) / bàn đang bị máy khác giữ | Chặn như `TransferItem` hiện có |
| In bếp | Điều chỉnh `TINCHEBIEN` hai chiều theo `GetChenhLechInCheBienChuyenDo` cho từng dòng, như Chuyển mặt hàng |
| Kho | Không trừ/hoàn kho lúc tách (kho trừ khi thanh toán). Bill đã trừ kho thì đã bị chặn vì đã thanh toán |
| Quyền | Dùng quyền **Chuyển mặt hàng sang hóa đơn khác** sẵn có (kèm đường hỏi mật khẩu người có quyền như nút Chuyển món) |
| Giao dịch | Mọi dòng + bill mới + tính lại 2 bill + in bếp + lưu vết trong **một transaction**; lỗi một dòng thì hủy hết |
| Lưu vết | `TLUUVET` trên cả hai bill: "Tách bàn từ <bàn gốc> sang <bàn đích>: <món> x<SL>, ...", người làm |
- Hoàn tác: không có nút riêng; dùng **Gộp bàn** hoặc Chuyển món ngược lại (luật gộp hiện có, không đổi).

## 4. Nghiệm thu (viết test service trước khi làm UI)
- [ ] Bill A×1 10.000, B×3 25.000, C×1, D×1 (190.000); tách B×1 + D×1 sang bàn trống: gốc 100.000, đích 90.000; bàn đích có bill mới, giữ đơn giá.
- [ ] Sang bàn đang có bill: món cộng vào bill đích, mã bill đích không đổi.
- [ ] Giảm bill 10% ở gốc, tách một phần: gốc giảm 10% trên tiền còn lại, đích không giảm. Giảm bill tiền cố định lớn hơn tiền còn lại: chặn.
- [ ] Dòng giảm 20% B×2, tách 1: mỗi bill giảm đúng 20% của 1 món; tổng giảm hai bill = giảm ban đầu (không nhân đôi).
- [ ] VAT 8%: tổng VAT hai bill = VAT trên tổng (sai lệch chỉ do làm tròn theo luật hiện hành, ghi rõ).
- [ ] Bill có tạm ứng: tách một phần được, tách hết bị chặn.
- [ ] Tách hết sang bàn trống: bàn gốc trống, bill sang bàn đích (như Chuyển bàn).
- [ ] Món đã in bếp 2/3, tách 2: `TINCHEBIEN` hai chiều đúng; phiếu bếp không in lại.
- [ ] Lỗi giữa chừng (vd bàn đích bị máy khác giữ): không bill nào thay đổi.
- [ ] Combo: tách dòng cha thì con đi theo; không chọn riêng con được.

## 5. Order từ xa (Chiến chốt 14/12: làm luôn)
- Trang order từ xa (điện thoại/máy tính bảng) có nút **Tách bàn** cạnh chuyển/gộp, cùng hai bước (chọn bàn đích, chọn SL từng dòng) theo giao diện web hiện có.
- Server: thêm đường gọi trong `RemoteOrderRouter.Transfer.cs`, gọi **cùng hàm service** với desktop (không viết luật riêng); quyền theo tài khoản đăng nhập trên thiết bị như các thao tác chuyển hiện có.
- Làm sau khi phần desktop + cảm ứng xong và qua nghiệm thu §4; thêm ca nghiệm thu: tách từ điện thoại, desktop thấy hai bàn cập nhật trong chu kỳ làm tươi.

## 6. Đã chốt (14/12)
- Q1 tách hết sang bàn trống: như Chuyển bàn. Q2 order từ xa: có (§5).
