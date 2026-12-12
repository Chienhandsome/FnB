# Rà soát logic app mới với app gốc (11/12/2026, base `89291d2`)

Chỉ báo, chưa sửa code. Nguồn gốc: `POS_TAP_SRC_EXPORT` + bản chép `DATA.fdb`. Chỉ BH3 được đo trên app gốc; các mục còn lại là đọc mã.

Cấu hình trong CSDL gốc (ảnh hưởng mức độ lệch): nhiều máy trạm bật, khuyến mại tự động tắt, giá theo giờ tắt, cho nợ tắt, tạm ứng đơn hàng tắt, nâng nhóm khách bật, làm tròn 1000, 20.000đ = 1 điểm, 1 điểm = 1000đ.

## 0. Tóm tắt
BH3 (mua x tặng y) **đã sửa theo gốc**, đã commit và bấm thử (`briefs/mua-x-tang-y-theo-goc.md`). Quyết định của Chiến 12/12:
1. **Thống kê (F9)**: làm; spec ở `specs/thong-ke-su-dung-dich-vu/` (chờ duyệt). Gốc có 2 quyền (xem xét tài khoản khác; thấy tiền/tab Mặt hàng, Thu chi), app mới thiếu cả hai.
2. **KM2** voucher: **CHẶN** như gốc, đã sửa `BuildValidatedVoucherIn` (đếm mọi bill chưa xóa tham chiếu voucher, không chỉ bill đã trả). Chưa commit.
3. **T4, T6** (lương): đã chốt (28/11, xác nhận 12/12), spec đã sửa.
4. Lệch nhỏ **BAN1, KHO3, BH5, BH4, BH1, KHO1, BH2** (và KHO2): **giữ như app mới**, không sửa.

**Vẫn chưa so được:** ràng buộc lưu/xóa danh mục (app gốc dựng bằng thư viện, không có mã form; phải bấm từng màn); số liệu báo cáo tự sinh; số dư màn Tồn quỹ; thanh toán chung.

## 1. Bán hàng và thanh toán

### Cần bạn chốt
- **BH1. Cờ `CONNO` khi trả bằng chuyển khoản/thẻ** (đọc mã). Gốc: `CONNO = 30` nếu **tiền mặt khách đưa** < tổng cộng (`Hóa đơn nhà hàng/code.cs`, `btnThanhToan_Click`). Mới: `CONNO = 30` chỉ khi còn nợ (`PaymentAllocationRules.cs`, `ConNoFlag`). Ví dụ bill 100.000 chuyển khoản đủ: gốc 30, mới 0. Chưa thấy app mới hay báo cáo gốc nào đọc cột này (chỉ màn thống kê cảm ứng). Nên giữ như mới.
- **BH2. Điểm tích lũy khi cấu hình "doanh số 1 điểm" = 0**: gốc coi là 1 (`Math.Max(...,1)`), mới cho 0 điểm. Chỉ xảy ra khi cấu hình trống. Rất nhẹ.

### Lệch có chủ ý (đã chốt) nhưng nên xem lại vì đổi tiền khách trả
- **BH3. Mua x tặng y (ĐÃ SỬA theo gốc, xem brief)** (**đã đo trên app gốc**). Spec `danh-muc-khuyen-mai.md` §4.5 chốt "công thức bán lẻ". Hóa đơn **nhà hàng** gốc làm khác: số tặng nằm **trong** số đã gọi. Đo trên bản chép (khuyến mại tự động bật, đợt thử mua 1 tặng 1, trà 20.000): gọi 2 ly, bấm F11, gốc chèn dòng "tttâ (Khuyến mại)" -20.000, **thu 20.000**. App mới (đọc mã) chèn thêm dòng tặng, **thu 40.000**, khách nhận 4 ly. Cấu hình gốc hiện đang **tắt** khuyến mại tự động: khi tắt, gốc thu 40.000 cho 2 ly (đã đo).

### Đã đối chiếu, khớp (đọc mã)
- Thành tiền dòng, tiền hàng, giảm giá mặt hàng, giảm giá bill theo tiền/%, phí dịch vụ, thuế, tổng cộng, làm tròn (nhánh không gộp tiền giờ).
- Tiền thanh toán, công nợ bill, còn lại, nợ cũ, tiền mặt/chuyển khoản/thẻ, điểm dùng, loại thanh toán = 0, số thứ tự trong ngày.

### Chưa dựng (không tác dụng với cấu hình hiện tại)
- Giá theo khung giờ của khu vực (`SuDungGiaTheoGio`), gồm tính lại giá lúc thanh toán.

### Lệch nhỏ (đọc mã)
- **BH4. Tăng số lượng bằng "Đặt số lượng" sau khi in tạm tính.** Gốc chặn hẳn hộp này (cả tăng), bắt dùng nút Thêm hoặc `+`. Mới chỉ chặn khi giảm (`TableService.Lines.cs`, `SetLineQty`). Tiền không sai.
- **BH5. Chặn giảm/xóa món đã in bếp, khi cùng một món nằm ở nhiều dòng** (mới chặt hơn gốc). Gốc cộng SL mọi dòng cùng tên rồi so với SL đã in; mới so SL của riêng dòng đang sửa (`TableService.Helpers.cs`, `CheckKitchenPrintBeforeReduceIn`). Ví dụ hai dòng Cà phê 2 và 3, bếp đã in 2, giảm dòng 3 còn 1: gốc cho (tổng còn 3), mới chặn. Xóa một dòng: gốc cho nếu tổng còn lại ≥ SL đã in, mới chặn luôn.

## 2. Kho và giá vốn

### Lệch có chủ ý (đã chốt, `specs/tinh-lai-gia-von.md` T1 đến T4)
- Không ghi đè giá vốn về 0 cho loại không được tính; chạy trong 1 transaction; tồn ≤ 0 giữ giá cũ; chỉ tính bill đã thanh toán.

### Cần bạn chốt
- **KHO1. Làm tròn giá vốn** (đọc mã). Gốc `Math.Round(x, 2)` (về số chẵn), mới làm tròn ra xa số 0 (`CostRecalcEngine.cs`). Ví dụ giá trị 100,125 / tồn 1: gốc 100,12, mới 100,13. Lệch tối đa 0,01đ, spec không ghi.
- **KHO2.** Xuất vật tư theo định lượng (2 cấp), tồn kho dùng khi bán: khớp. Xuất lại định lượng đổi mật khẩu xác nhận và phạm vi theo spec `xuat-lai-dinh-luong.md` (có chủ ý).

## 3. Công nợ và quỹ
- Nợ cũ lúc thanh toán (`GetNoCu`): khớp. Mới bỏ thêm chứng từ đã xóa mềm.
- Màn công nợ khách/NCC: đã đo trên app gốc ở đợt 1 (`doi-chieu-tien-kho.md` §6), lệch đã chốt.
- Sổ quỹ: theo `specs/quy-tien.md` (thiết kế lại có chủ ý), đợt này **chưa so lại** với màn Tồn quỹ gốc.

## 4. Khuyến mãi, thẻ, điểm
- **KM2. Voucher có ngày phát hành sau hôm nay**: mới chặn, gốc không kiểm. Voucher "đã dùng": gốc tính mọi bill; **đã sửa 12/12 theo gốc** (đếm mọi bill chưa xóa, chặn hai bill chưa trả cùng voucher).
- **KM3. Điểm khi tính theo tổng doanh số** (cách tính 0; đang dùng cách 1 nên chưa ảnh hưởng): gốc giữ số lẻ và cộng cả bill chưa thanh toán; mới làm tròn xuống, chỉ bill đã thanh toán.
- **KM1, có chủ ý** (`khach-hang-than-thiet.md`, chốt 27/11 "chỉ nâng, không hạ"): gốc tự đổi nhóm khách theo điểm có thể **hạ** nhóm, mới chỉ nâng.
- Cách tính điểm theo từng hóa đơn (đang dùng), số dư thẻ trả trước, quy đổi điểm ra tiền: khớp.

## 5. Lương
- Công thức lương theo ca, theo tháng, tháng theo ca, ngày nghỉ T7/CN, tỉ lệ ca 0 = 100, nghỉ có phép được tính, thưởng, phạt, tạm ứng, thực nhận: **khớp** (đọc mã).
- Khác có chủ ý theo spec `nhan-su-tinh-luong.md` (T1 đến T10). T4 (bỏ: chế độ Chấm công vẫn ghi tiền như gốc) và T6 (tạm ứng chỉ cộng `CHI`) đã chốt, Chiến xác nhận 12/12.

## 6. Báo cáo
- Các báo cáo viết bằng SQL (đang bật ở gốc): so chữ từng dòng, **khớp**; khác nhau chỉ ở `CAST` tham số ngày và các điểm đã chốt (công nợ NCC tổng hợp, `STATUS = 30`, trọn ngày cuối, dòng LÃI LỖ của KQKD). "Chi tiết hoạt động trong ngày" viết lại bằng câu SQL riêng, đọc mã thấy cùng điều kiện lọc.
- Báo cáo "cấu hình bàn khu vực" (bảng giá theo giờ): thuộc phần tính giờ, bỏ.
- Các báo cáo **tự sinh** (khoảng 70, SQL gốc nằm trong thư viện, không đọc được): đợt này **chưa so số**.

## 7. Chức năng app gốc có, app mới còn báo "chưa hỗ trợ"
- **Màn Sử dụng dịch vụ: nút "Thống kê (F9)"** (`ServiceOrderView.Actions.cs`). Gốc mở bảng thống kê trong ngày: hóa đơn, thu chi, mặt hàng, mở lại bill, in báo cáo; có 2 quyền: "Xem thống kê của các tài khoản khác" và "Thống kê trong Sử dụng dịch vụ" (không có thì tiền về 0, ẩn tab Mặt hàng, Thu chi, nút In). Spec: `specs/thong-ke-su-dung-dich-vu/`.
- Menu chuột phải bàn: "Mở bàn từ đặt trước".
- Danh mục khách hàng: "Thêm nhanh (excel)", "Cập nhật nhanh (excel)".
- Danh mục: "Đặt giá trị", "Thuộc tính", "Sắp xếp theo", "Biểu tượng"; hộp phòng: nút bật/tắt đèn.

## 8. Phân quyền và danh mục
- Đã so các quyền gốc kiểm trong mã form với hằng quyền app mới: chỉ thiếu quyền "Xem thống kê của các tài khoản khác" (do thiếu màn ở mục 7).
- Danh mục (ràng buộc lưu, xóa của từng danh mục): đợt này **chưa so lại**.

## 9. Rà tiếp tối 11/12: bàn, trả đồ, hủy, chứng từ kho (đọc mã)
### Khớp
- Chuyển bàn, gộp bàn: điều kiện chặn (đã in tạm tính, đã thanh toán, bàn giữ, đặt trước, khác % giảm), cập nhật giá theo khu vực, lưu bill hủy khi gộp. Mới chặn thêm bill có tạm ứng.
- Chuyển mặt hàng: yêu cầu bàn đích đang mở, tách dòng, bù phiếu in bếp.
- Trả đồ: danh sách món trả được và dòng số lượng âm. Điều kiện in bếp trong mã gốc đã bị vô hiệu, nên không lệch.
- Hủy bill: đã thanh toán, quá `ThoiGianChoPhepHuyBill` (50 phút), bill thuộc nhóm. Mới chặn thêm bill có tạm ứng hoặc phiếu cọc.
- Chứng từ kho: công thức kiểm kê, kiểm tồn khi xuất/chuyển. Chiết khấu và làm tròn đã sửa trước đây (`doi-chieu-tien-kho.md` §2).
- Quản lý bán hàng, hủy bill đã thanh toán: xóa cùng các bảng như gốc.

### Lệch nhỏ, cần bạn chốt
- **BAN1. Chuyển một phần dòng đang giảm theo tiền.** Gốc giữ nguyên số tiền giảm ở dòng cũ, dòng mới tính theo %. Mới chia số tiền giảm theo tỉ lệ số lượng (`SplitLineToTargetIn`). Ví dụ 2 ly 20.000 giảm 4.000, chuyển 1: gốc còn lại giảm 4.000 và dòng mới giảm thêm theo %; mới mỗi dòng 2.000. Mới hợp lý hơn.
- **KHO3. Chặn âm kho khi xuất/chuyển.** Gốc chỉ xét cờ của kho. Mới bỏ chặn nếu bật `ChoPhepAmKho` toàn hệ thống. Hiện cấu hình này chưa bật nên chưa ảnh hưởng.

### Màn Tồn quỹ
- Thiết kế lại theo `specs/quy-tien.md` (có chủ ý), chưa đo số dư so với màn gốc.

## 10. Thử de4dot trên bản cài 12/12 (không phải rà logic, ghi kèm vì cùng đợt)
Theo sau báo cáo red-team ngoài (`D:\DownLoad\bao-cao-redteam-11-12.md`), thử đo thật việc gỡ obfuscate (Muse chưa đo được vì test trên Linux). Không đụng repo hay bộ cài thật; chạy trên bản chép 5 assembly trong thư mục tạm của phiên, đã xóa sau khi xong.

- Công cụ: de4dot-cex v4.0.0 (bản chính thức, công cụ chuyên gỡ ConfuserEx), tải về và kiểm nội dung zip trước khi giải nén.
- Tự dò obfuscator: báo cả 5 file "Unknown" (không nhận ra). Ép kiểu `-p crx` (ConfuserEx) thì nhận đúng.
- `Kazuko_FnB.exe`: crash hẳn (ngoại lệ nội bộ của de4dot), kể cả khi tắt cflow-deobfuscation (`--no-cflow-deob`). Không ra file.
- 4 DLL còn lại (Data, Domain, Infrastructure, Services): chạy xong nhưng 3.000–8.600 lỗi/cảnh báo mỗi file, dung lượng tụt còn 25–30% bản gốc.
- Nạp thử bản de4dot xuất ra (reflection-only): phần lớn kiểu không nạp được, nhiều hàm báo "không có RVA" (mất thân hàm, không phải được giải mã). Tên lớp phần lớn vẫn là chuỗi ngẫu nhiên; chỉ vài lớp phụ đổi thành tên chung (`Class0`, `Struct4`).
- Không có chuỗi SQL nào xuất hiện thêm; số chuỗi đọc được trong bản de4dot xuất ra **ít hơn** bản gốc.
- `Domain.dll`: tên enum (`AppFoodPlatform`, `AppFoodStatus`...) đọc được, nhưng đây là **chủ ý giữ nguyên** từ lúc obfuscate (để JSON/cấu hình chạy đúng), không phải điều de4dot phục hồi được.

**Kết luận:** với de4dot-cex (công cụ miễn phí phổ biến nhất cho việc này), trên bản build hiện tại, không gỡ được logic nghiệp vụ — nó phá hỏng assembly nhiều hơn là giải mã ra được. Chỉ chứng minh công cụ này thất bại; không loại trừ khả năng công cụ khác hoặc người vá tay làm tốt hơn.
