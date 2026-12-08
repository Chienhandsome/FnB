# Nghiệm thu, kế hoạch, rủi ro

## Acceptance criteria

Trạm và F10
1. Cấu hình ▸ Trạm chế biến: thêm "Quầy trà sữa" (máy A), "Bếp mì" (máy B); tên trùng bị chặn; tắt mở app vẫn còn.
2. Máy order thứ hai (cùng CSDL) thấy đúng 2 trạm và máy in đã gán, không phải cấu hình lại.
3. Nhóm "Trà sữa" gán Quầy trà sữa, nhóm "Mì" gán Bếp mì, nhóm "Nước suối" không đưa vào trạm.
   Order 1 trà sữa + 1 mì + 1 nước suối, F10: máy A ra phiếu chỉ có trà sữa, máy B ra phiếu chỉ có mì, nước suối không in.
4. Gọi thêm 1 trà sữa, F10: chỉ máy A in 1 trà sữa. Giảm mì, F10: máy B in dòng âm.
5. Máy in của Bếp mì không có trên máy: F10 báo lỗi Bếp mì, máy A vẫn in; sửa máy in rồi F10 lại thì in phần mì còn thiếu.
6. Trạm ngừng dùng: món của nó không in; hộp sửa nhóm không chọn được trạm đó.
7. Xóa trạm còn nhóm gán bị chặn.
8. Nhóm con không gán trạm in theo trạm của nhóm cha.
9. Cờ "mỗi món một phiếu", "in đơn giá", số liên trạm hoạt động; chuyển/gộp bàn không in lặp.

Thuế
10. Không đặt thuế suất riêng cho nhóm nào: tiền thuế, tổng cộng mọi bill thử (có/không giảm giá, phí DV) bằng bản cũ.
11. Ví dụ §5 nghiep-vu: trà sữa 100.000 (8%) + mì 100.000 (10%), giảm 10% ⇒ Tiền thuế 16.200, Tổng cộng 196.200.
12. Một nhóm 8%, nhóm còn lại chưa đặt, Thuế % bill 10%: thuế = phần 8% + phần 10% đúng công thức; sửa Thuế % bill
    chỉ đổi phần nhóm chưa đặt.
13. Thanh toán lưu `TILETHUE`, `TIENTHUE`, `TONGCONG` khớp màn hình; Quản lý bán hàng mở lại đúng số.
14. Điều chỉnh hóa đơn: sửa bill tính lại theo thuế suất hiện tại.
15. HĐĐT (môi trường thử): bill hai thuế suất ra hai thuế suất trên dòng, tổng khớp bill.
15a. Bộ tính HĐĐT ví dụ [hddt-nhieu-thue-suat.md](hddt-nhieu-thue-suat.md) §5: hai dòng chiết khấu −10.000 (8%, 10%),
    thuế 7.200 và 9.000, tổng 196.200. Có phí dịch vụ: hai dòng phí theo tỉ lệ, tổng phí khớp bill.
15b. Bill không có nhóm thuế suất riêng: HĐĐT y hệt bản cũ (cả chế độ cộng thuế và gồm thuế).
15c. Bill `TILETHUE = 0` có một nhóm 8%: dòng nhóm 8% cộng thuế, dòng khác gồm thuế theo mã mặc định, tổng khớp.
15d. Nhóm đặt thuế suất 7%: chặn xuất HĐĐT, báo tên nhóm.

Ảnh và chung
16. Nhóm có ảnh hiện ảnh ở cây chọn món của Sử dụng dịch vụ và Quản lý bán hàng; nhóm không ảnh chữ thẳng hàng.
17. Sao lưu rồi phục hồi sang thư mục khác: trạm, gán nhóm, thuế suất còn nguyên.
18. Xóa file `DATA_TRAM.FDB`: app tự tạo lại rỗng, bán hàng tính thuế như cũ, F10 báo chưa có trạm.
19. Build đạt, `Test-Rules.ps1` ĐẠT; selftest mới cho công thức thuế (mục 10–12), phân tuyến trạm (3–8) chạy khi Chiến đồng ý.

## Kế hoạch implement

1. **Data**: `KitchenStationStore` (tạo file/bảng, phiên bản schema), `KitchenStationRepository` (CRUD trạm, đọc/ghi
   `TR_NHOM`, đọc bảng nhóm → trạm/thuế suất có kế thừa cha). `KitchenStationBackupCompanion` + nối vào sao lưu/phục hồi
   tay và tự động.
2. **Services – thuế**: `OrderCalculator` nhận thêm thuế suất theo dòng (hàm tra `ProductGroupId → rate?`);
   `CalcTotalsFromSubtotals` thêm tham số `Σ(a_i r_i)/A` (mặc định = `tileThue` để chỗ gọi khác không đổi).
   Nối ở `TableService.Helpers` và `OrderModePolicy` (hai chỗ gọi `CalcTotals`). Selftest so công thức cũ/mới.
3. **Services – HĐĐT**: `EInvoiceCalculator` thuế theo dòng (§6), mã thuế suất từng dòng.
4. **Services – F10**: `KitchenPrintRules.BuildBatches` theo trạm (thay khối theo loại đồ); `ServicePrintRepository`
   đọc thêm `DNHOMMATHANGID` cho dòng chờ in; chỉ ghi `TINCHEBIEN` cho trạm in thành công.
5. **UI**: trang Trạm chế biến trong `ConfigDialog` (file partial mới) + `KitchenStationEditDialog`; hai hàng mới trong
   `ProductGroupEditDialog`; `KitchenPrintDialog` bỏ phần gán máy in; `MenuPickerView` thêm `ImageList`.
6. Docs: brief, `hieu-qua.md`; ghi chú trong spec in chế biến cũ (`in-dot-2.md`, `he-thong.md`) là phân tuyến theo loại
   đồ đã thay bằng trạm.

## Rủi ro / câu hỏi mở

- R1. **Nhà cung cấp HĐĐT** đang dùng có nhận nhiều thuế suất trên một hóa đơn không (5 nhà: VNPT, Viettel, MobiFone,
  BKAV, EasyInvoice). Nếu một nhà không nhận: chặn xuất HĐĐT bill nhiều thuế suất và báo rõ. Cần kiểm tài liệu từng nhà.
- R2. Báo cáo hoặc màn nào tự tính lại thuế từ `TILETHUE × cơ sở` sẽ lệch với `TIENTHUE` khi có thuế suất riêng.
  Phải rà các chỗ đọc `TILETHUE` (báo cáo, in hóa đơn) và chỉ dùng `TIENTHUE` đã lưu.
- R3. Máy in lưu theo tên: các máy khác tên máy in thì không in được (đã chấp nhận ở Q3); phương án sau: thêm máy in theo
  từng máy làm ghi đè.
- R4. Các mục **[mặc định Claude]** ở nghiep-vu.md (kế thừa nhóm cha, xóa trạm bị chặn, trạm lỗi chỉ ghi phần in được,
  thuế riêng vẫn tính khi Cấu hình tắt thuế, HĐĐT thuế theo dòng, file phụ lỗi) cần Chiến xác nhận.
- R5. Quán đang in chế biến theo loại đồ: sau khi cập nhật, phải tạo trạm và gán nhóm thì F10 mới in. Cần ghi chú khi
  phát hành (hoặc tự tạo sẵn trạm theo máy in loại đồ cũ trên máy đầu tiên mở app — chưa làm, chờ Chiến).
- R6. Spec loại nặng: chỉ code khi Chiến duyệt; selftest công thức thuế là bắt buộc trước khi giao (xin chạy).
