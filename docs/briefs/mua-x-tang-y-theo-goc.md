# Mua x tặng y theo hóa đơn nhà hàng gốc (11/12/2026)

- Base `89291d2`, chưa commit (nằm trong thư mục làm việc).
- Đã làm: `BuyXGetYRules` + dòng `KM` âm tiền (`TableService.Promotions.Deductions.cs`); đọc `TUGIO`/`DENGIO`; theo công tắc khuyến mại tự động; không in bếp dòng KM. Spec §4.5 đã sửa.
- Chiến chốt: khác món thì trừ đủ như gốc, có thể quá số món tặng trên bill.
- Đã kiểm: build, `Test-Rules.ps1` đạt.
- Chưa kiểm: không chạy selftest, chưa bấm trên app. Selftest khuyến mại cũ còn theo công thức bán lẻ.
- Test tay: bật khuyến mại tự động, đợt mua 1 tặng 1, gọi 2 ly thấy dòng "(Khuyến mại)" âm; tắt công tắc thì không trừ; giảm còn 1 ly dòng KM mất; in bếp không có dòng KM.
