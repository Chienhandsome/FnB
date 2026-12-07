# Brief: khảo sát màn "Báo cáo" (nút trên thanh nút) của app gốc

- Ngày 07/12/2026, base `origin/main` @ `29574ac`. Chỉ đọc/bấm thử, không sửa code, chưa commit.
- Kết quả: [`docs/specs/bao-cao/khung-man-bao-cao-goc.md`](../specs/bao-cao/khung-man-bao-cao-goc.md).
- Lượt 1: bấm 3 tab con, menu mốc ngày, Tùy chọn tham số, Thiết kế mẫu (đóng không ghi), Xem dữ liệu thô, Hiển thị, nháy đúp.
- Lượt 2 (Chiến hỏi vì sao chưa thử): DB gốc `POS TAP` cũng gần rỗng, nên chèn 8 hóa đơn thử vào bản chép `fnb-agy-work\_tmp\pos-tap-goc` (sao lưu `DATA.truoc-seed-0712.fdb`); thử Lọc F3, F12, Xem, dữ liệu thô có số, Thiết kế mẫu của báo cáo SQL; đổi tạm giá trị ban đầu để đo 7 ngày / Tuần này / Tất cả rồi trả lại blob cũ.
- Lệch bản mới: "N ngày gần nhất" gốc = hôm nay − N (bản mới − (N−1)); tuần gốc bắt đầu Chủ nhật (giá trị ban đầu "Tuần này" ra CN→CN, 8 ngày); bản mới chưa có tab Báo cáo, menu mốc ngày đầy đủ, mục "Tất cả".
- Còn: Chiến quyết có làm tab Báo cáo không, ô Lọc theo giá trị thô hay chữ hiển thị (mốc ngày: Chiến bảo sửa, xem patch dưới). Chưa bấm In; chưa đo 15/45/90 ngày, Năm nay.
- Bản chép `fnb-agy-work` giờ có 8 hóa đơn thử (HDT01–HDT08); muốn về trạng thái cũ thì chép lại `DATA.truoc-seed-0712.fdb`.

## Patch mốc ngày (07/12)

- Patch `patches/moc-ngay-bao-cao.patch`, apply trên `29574ace9e5266c8f1a094e8dc4553e5f3b62f79` (`git apply --check` đạt trên worktree sạch và cả thư mục chính).
- `AutoReportDatePresets.ComputeRange`: "N ngày gần nhất" = hôm nay − N; "Tuần này" = Chủ nhật → Thứ Bảy (theo menu mũi tên app gốc; giá trị ban đầu app gốc ra CN→CN 8 ngày nhưng không báo cáo nào dùng). Ca selftest B5 sửa theo mốc mới.
- Kiểm: MSBuild 0 lỗi (cảnh báo tham chiếu cũ), Test-Rules ĐẠT. Chưa chạy selftest, chưa bấm tay.
- Chưa làm: mục "Tất cả" (không lọc ngày), menu mốc đầy đủ (Hôm qua, Tuần/Tháng/Quý trước, Tháng 1–12, Năm ngoái), tab Báo cáo.
