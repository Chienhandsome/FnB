# Mua x tặng y theo hóa đơn nhà hàng gốc (11/12/2026)

- Base `89291d2`, đã commit `670a436` và push.
- Đã làm: `BuyXGetYRules` + dòng `KM` âm tiền (`TableService.Promotions.Deductions.cs`); đọc `TUGIO`/`DENGIO`; theo công tắc khuyến mại tự động; không in bếp dòng KM. Spec §4.5 đã sửa.
- Chiến chốt: khác món thì trừ đủ như gốc, có thể quá số món tặng trên bill.
- Đã kiểm: build, `Test-Rules.ps1` đạt.
- Đã bấm thử 12/12 trên bản chép dữ liệu: cùng món (2 ly -> trừ 1 ly, tổng 30.000) và khác món (mua 2 Ca phe sua tặng Tra dao, bill có 1 Tra dao -> dòng KM x2 = -60.000; chưa có Tra dao thì không trừ). Chưa thử: hộp thanh toán sau khi bấm thanh toán, in bếp, khung giờ.
- Selftest khuyến mại (`SelfTest.Promotion.Apply.cs`, `.Apply.Db.cs`, `.Apply.Ui.cs`) đã sửa theo công thức nhà hàng 12/12 (dòng KM thay dòng tặng giá 0; bỏ kiểm chặn âm kho dòng tặng vì không còn dòng tặng). Chỉ build, chưa chạy selftest.
- Test tay: bật khuyến mại tự động, đợt mua 1 tặng 1, gọi 2 ly thấy dòng "(Khuyến mại)" âm; tắt công tắc thì không trừ; giảm còn 1 ly dòng KM mất; in bếp không có dòng KM.
