# Brief: Kivaro Trà Sữa

Spec [kivaro-tra-sua](../specs/kivaro-tra-sua/index.md), ĐÃ DUYỆT 25/12. **Cả 4 đợt đã lên `main` 25/12:** `545d3fb` (code, agy 8 vòng), `de5b4f8` (bộ cài, dữ liệu mẫu, thư mục cấu hình; Claude viết, Chiến cho phép đẩy).

## Đã làm
- Đợt 1: tên, mã key, thư mục, cổng, dịch vụ máy chủ, bộ cài, dữ liệu mẫu riêng theo `AppBrand`. Cổng ghép máy con 3066 (FnB 3065).
- Đợt 2: khai báo món, size, topping; hộp chọn ly desktop và cảm ứng; tiền, kho, giá vốn.
- Đợt 3: tem ly 50×30 và 40×30, máy in tem theo trạm, in lại tem. Phiếu bếp và màn hình bếp không ra dòng topping lẻ.
- Đợt 4: bán tại quầy hai màn, đơn đang chờ, báo cáo "Topping đã bán". Hóa đơn in lựa chọn dưới tên ly và "Đơn #027".
- Sao lưu, phục hồi kèm tệp `_TRASUA`. Tạo dữ liệu mới thì khai sẵn 3 món, 6 size, 4 topping.
- Bộ cài: `installer/Output/KivaroTraSua-Setup-1.1.3.exe`, `KivaroFnB-Setup-1.1.3.exe`. Đóng lại: `installer/Build-Installer.ps1 -Edition TraSua`.
- Quyết định tự chốt: [tam-chot.md](../specs/kivaro-tra-sua/tam-chot.md).

## Đã kiểm
- Build cả hai bản 0 lỗi, `Test-Rules` ĐẠT, Claude đọc hết diff. Khai dữ liệu mẫu chạy thật trên bản chép `TEMPLATE.FDB`, hai lần không trùng.

- Selftest 25/12 (chỉ sửa mã kiểm thử, không sửa mã bán hàng): ca trà sữa 72/72 đạt ở bản Trà Sữa. Ca cũ bản FnB trùng mốc (2526 đạt, 41 lỗi có sẵn). Bản Trà Sữa có thêm 3 ca đỏ do ca cũ viết riêng cho FnB: tên thư mục "Kivaro FnB" và menu Báo cáo không có "Topping đã bán".

## Còn
- Lỗi có sẵn ở cả hai bản: món con của combo có lúc hiện trên dòng combo (`ServiceOrderRepository.cs`, xếp theo TIMECREATED rồi ID ngẫu nhiên; thử 8 lần bị 4). Đã sửa 25/12 (`5a73bca`), có trong bộ cài 1.1.2 đóng lại sau commit này. Script 60 hóa đơn thử: bản cũ sai 60, bản mới sai 0 ở cả hai bản. Chạy lại selftest sau khi sửa: 72/72 ca trà sữa đạt ở cả hai bản, ca combo đạt thêm 8/8 lượt; ca cũ không có lỗi mới do bản sửa. Hai ca phụ thuộc tốc độ (mở màn 1.000 khách, đếm ngược tự in) đỏ khi chạy 12 nhóm cùng lúc, chạy riêng thì đạt.
- Điểm 14: số ly ở "Đơn đang chờ" chỉ đếm ly (`MilkTeaLineRules.CountCups`). Script trên bản chép: đơn trộn ra đúng 6 ly, đơn chỉ có bánh ra 0, ở cả hai bản. Selftest nhóm trà sữa chạy lại (thêm một ca cho cách đếm): 73/73 đạt ở cả hai bản; các nhóm ca cũ không chạy lại. Có trong bộ cài 1.1.2 đóng lại sau commit này.
- Bản 1.1.3 (27/12): gộp bán theo gói, trả món báo bếp, sửa 41 ca selftest từ `main`. Selftest đủ 159 nhóm ca ở cả hai bản: không có lỗi mới. Bản Trà Sữa còn 3 ca đỏ đã biết (thư mục "Kivaro FnB", T1 và T6 của menu Báo cáo có thêm "Topping đã bán"). Ca mở màn 1.000 khách dao động 0,6–1,3 giây quanh mức 1 giây, bản 25/12 cũng vậy (0,6–1,2 giây).
- Chưa mở app, chưa chụp màn, chưa cài/gỡ thật, chưa in tem ra máy thật: [kivaro-tra-sua-can-test.md](kivaro-tra-sua-can-test.md).
- Trước phát hành: Q4 (thêm mã `KIVARO-TRASUA` trên máy chủ key). Ảnh nền giữ bản hiện tại (Chiến chốt 25/12).
