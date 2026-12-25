# Nghiệm thu, kế hoạch, câu hỏi

## 1. Tiêu chí
Tách vỏ
- [ ] A1. Build mặc định vẫn ra Kivaro FnB: AppId, thư mục, cổng, mã key, lối tắt không đổi. Cài đè lên 1.1.2 giữ nguyên dữ liệu và key.
- [ ] A2. Cài cả hai bản trên một máy, mở cùng lúc: mỗi bản một thư mục dữ liệu, một cổng, hạn dùng thử riêng. Gỡ một bản thì bản kia vẫn chạy.
- [ ] A3. Bản trà sữa không còn chữ "Kivaro FnB" ở màn hình, web điện thoại, bản in, bộ cài. Tìm trong mã: không còn chỗ ghi cứng ngoài `AppBrand`.
- [ ] A4. Key FnB không mở được bản trà sữa và ngược lại (thử với máy chủ giả).
- [ ] A5. Màn đăng nhập ở 1366×768 và 1920×1080: chữ "TRÀ SỮA" không bị che.
- [ ] A6. "Tạo dữ liệu mới" có menu mẫu, khu vực Tại quầy, bán được ngay.

Ly và tiền
- [ ] B1. Ví dụ [nghiep-vu.md](nghiep-vu.md) §2: ly 48,000, 3 ly 144,000, giảm 10% còn 129,600. Desktop và cảm ứng ra cùng số.
- [ ] B2. Hai ly giống hết thì gộp; khác đường, đá, topping hoặc số phần thì tách dòng.
- [ ] B3. Tăng 1 lên 3 ly, giảm về 2, xóa: số topping đi theo đúng.
- [ ] B4. Chuyển một ly sang đơn khác, tách bàn, gộp bàn, trả ly, điều chỉnh hóa đơn: topping đi cùng, tổng tiền hai bên khớp.
- [ ] B5. Tổng tiền trên hóa đơn in, hóa đơn điện tử, báo cáo doanh thu, báo cáo mặt hàng bằng nhau; topping không bị cộng hai lần.
- [ ] B6. Lỗi giữa chừng khi thêm ly: không có ly thiếu topping trong CSDL.
- [ ] B7. Ly M 50% đường đã gửi bếp, ly M 100% đường chưa gửi: tài khoản không có quyền vẫn xóa được ly chưa gửi, không xóa được ly đã gửi.

Kho và giá vốn
- [ ] C1. Bán 2 ly L, mỗi ly 2 phần trân châu: nguyên liệu trừ theo định lượng L × 2 và trân châu × 4.
- [ ] C2. Kho chặn âm, trân châu còn 3 phần: gọi 2 ly × 2 phần bị chặn, câu báo có tên topping.
- [ ] C3. Vốn một ly 15,000 theo ví dụ §5. Chạy "Tính lại giá vốn" xong vẫn gồm topping; dòng combo thường không đổi so với trước.
- [ ] C4. "Xuất lại định lượng" cho ra đúng số vật tư như lúc bán.

Bếp, tem, quầy
- [ ] D1. Gửi 3 ly: 3 tem, đánh số 1/3 đến 3/3. Gọi thêm 1 ly: chỉ ra 1 tem.
- [ ] D2. Phiếu chế biến và màn hình bếp: một dòng ly, topping không thành món riêng. Combo thường như cũ.
- [ ] D3. Tắt máy in tem rồi gửi: có báo lỗi; bật lại, gửi lần nữa thì ra tem.
- [ ] D4. Tem thật khổ 50 × 30 và 40 × 30: ly dài nhất vẫn đọc đủ size, đường, đá, topping.
- [ ] D5. Vào màn cảm ứng rồi thoát, không chọn món: không sinh hóa đơn.
- [ ] D6. Hai máy bấm Đơn mới và chọn món cùng lúc, 100 lần: 200 đơn, không trùng chỗ, không trùng số.
- [ ] D7. Bán một ly mặc định tại quầy, từ đơn mới tới thanh toán xong: không quá 5 lần chạm.

Không hỏng bản FnB
- [ ] E1. Bản FnB không hiện gì của trà sữa, không tạo tệp `_TRASUA`.
- [ ] E2. Build Debug và Release cả hai bản 0 lỗi; `Test-Rules.ps1` ĐẠT.

Dữ liệu
- [ ] F1. Sao lưu rồi phục hồi bản trà sữa: món gốc, size, topping còn đủ.

## 2. Các đợt
| Đợt | Nội dung | Tiêu chí |
|---|---|---|
| 1 | Tách vỏ, bộ cài, ảnh nền, dữ liệu mẫu cơ bản. **Có bản để demo** | A1–A6, E2 |
| 2 | Tệp `_TRASUA`, màn khai báo, hộp chọn ly hai màn, tiền, kho, giá vốn, dòng phiếu bếp | B1–B7, C1–C4, D2, E1, F1 |
| 3 | Tem ly, cấu hình máy in tem, in lại | D1, D3, D4 |
| 4 | Đơn tại quầy hai màn, đơn đang chờ, báo cáo topping | D5–D7 |
| 5 | Hộp chọn ly trên điện thoại order | Viết khi tới đợt |

- Mỗi đợt lên `main` riêng. Bán cho khách sau khi xong đợt 3; đợt 4 làm thao tác nhanh hơn.
- Theo `docs/workflow-agy.md`: `agy` viết code, Claude kiểm. Phần tiền, kho, giá vốn Claude tự đọc lại từng dòng.
- Selftest cho B, C: viết sẵn, **hỏi Chiến trước khi chạy**.
- **Trùng chỗ với máy chủ, máy con:** đợt 1 sửa `AppPaths`, `ServerInstaller`, bộ cài, là những tệp phiên đó đang làm. Đợt 1 chỉ bắt đầu khi phiên kia vừa đẩy xong một đợt và đang nghỉ.

Tệp chính đụng tới: `AppBrand` và nhóm ở [tach-vo.md](tach-vo.md) §3; `TableService.Lines/Helpers/ReturnItems/SplitTable/TransferItem`, `BillAdjustService`, `KitchenPrintRules`, `ServicePrintRepository`, `CostRecalc*`; `ServiceOrderView*`, `TouchOrderForm*`, `PrinterSetupDialog*`. Màn và luật mới nằm ở tệp mới, dưới 500 dòng.

## 3. Rủi ro
- **R1. Mượn cách ghi combo.** Nhiều chỗ nhận ra combo bằng loại mặt hàng, ly thì không phải loại combo, nên dễ sót một chỗ. Đợt 2 phải rà hết nơi dùng `ComboParentId`, `ComboId`, `TypeCombo` trước khi viết.
- **R2. Khuyến mại.** Mua X tặng Y và các kiểu khuyến mại khác với ly có topping chưa đọc hết mã. Dự kiến: ly tặng không kèm topping. Kiểm ở đầu đợt 2, lệch thì hỏi Chiến.
- **R3. Mã key.** Máy chủ chưa khai `KIVARO-TRASUA` thì khách không kích hoạt được. Phải có trước khi phát hành, không chặn việc code.
- **R4. Máy in tem.** Chưa biết quán dùng máy nào. D4 cần máy thật.
- **R5. Chọn bản lúc build:** đã thử 25/12 trên bản chép tạm, Release cả hai bản build 0 lỗi, tên trong DLL đúng từng bản. Cách làm ở [kế hoạch đợt 1](../../plans/kivaro-tra-sua-dot-1.md). Chưa thử F5 trong Visual Studio.

## 4. Đã chốt (Chiến duyệt theo đề xuất, 25/12)
- **Q1. Điện thoại order:** làm hộp chọn ly ở đợt 5. Từ đợt 2 tới lúc đó, điện thoại chặn món có size và báo "Món này gọi tại quầy".
- **Q2. Menu:** ẩn Đặt bàn, Báo giá, Khách đặt hàng trong dữ liệu mẫu. Giữ Sơ đồ bàn.
- **Q3. Ảnh nền (Chiến chốt 25/12):** giữ ảnh hiện tại, kể cả khi phát hành; không cần thay bản khác.

Còn chờ, không chặn code:
- **Q4.** Người thêm mã `KIVARO-TRASUA` trên máy chủ key và ghi dải cổng 8330–8350 vào tài liệu Kivaro chung. Phải xong trước khi phát hành.
