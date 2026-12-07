# Brief: khảo sát màn "Báo cáo" (nút trên thanh nút) của app gốc

- Ngày 07/12/2026, base `origin/main` @ `29574ac`. Chỉ đọc/bấm thử, không sửa code, chưa commit.
- Kết quả: [`docs/specs/bao-cao/khung-man-bao-cao-goc.md`](../specs/bao-cao/khung-man-bao-cao-goc.md).
- Lượt 1: bấm 3 tab con, menu mốc ngày, Tùy chọn tham số, Thiết kế mẫu (đóng không ghi), Xem dữ liệu thô, Hiển thị, nháy đúp.
- Lượt 2 (Chiến hỏi vì sao chưa thử): DB gốc `POS TAP` cũng gần rỗng, nên chèn 8 hóa đơn thử vào bản chép `fnb-agy-work\_tmp\pos-tap-goc` (sao lưu `DATA.truoc-seed-0712.fdb`); thử Lọc F3, F12, Xem, dữ liệu thô có số, Thiết kế mẫu của báo cáo SQL; đổi tạm giá trị ban đầu để đo 7 ngày / Tuần này / Tất cả rồi trả lại blob cũ.
- Lệch bản mới: "N ngày gần nhất" gốc = hôm nay − N (bản mới − (N−1)); tuần gốc bắt đầu Chủ nhật (giá trị ban đầu "Tuần này" ra CN→CN, 8 ngày); bản mới chưa có tab Báo cáo, menu mốc ngày đầy đủ, mục "Tất cả".
- Còn: Chiến quyết có làm tab Báo cáo không, ô Lọc theo giá trị thô hay chữ hiển thị (mốc ngày: Chiến bảo sửa, xem patch dưới). Chưa bấm In; chưa đo 15/45/90 ngày, Năm nay.
- Bản chép `fnb-agy-work` giờ có 8 hóa đơn thử (HDT01–HDT08); muốn về trạng thái cũ thì chép lại `DATA.truoc-seed-0712.fdb`.

## Mốc ngày báo cáo (07/12, agy)

- Patch `patches/moc-ngay-bao-cao.patch` bỏ, không apply: agy làm thay theo spec `docs/specs/bao-cao/moc-ngay.md`.
- agy vòng 1 (gemini-4-neon-high, 1000 s), đã push `5679ff5`, issue #88. Nút ▼ + menu đầy đủ (Từ trước, Hôm qua, Tuần/Tháng/Quý/Năm trước, Tháng ▸, Quý ▸, Tất cả) cho báo cáo tự sinh; menu rút gọn cho báo cáo SQL có @FromDate/@ToDate. N ngày = T−N, tuần CN→T7.
- Kiểm: đọc hết diff, build 0 lỗi, Test-Rules ĐẠT. Selftest (Chiến bảo chạy) trên `5679ff5`: 1889/1890, MN-1..MN-5 và B5 đạt; lỗi duy nhất `BookingEditDialog A2` (prev=0) là ca chập chờn: chạy riêng 4 lần đạt, chạy lại toàn bộ 1890/1890. Chưa bấm tay.
- Còn: Chiến bấm thử (xem issue #88); Quý N chưa đo trên app gốc; tab Báo cáo (Tất cả/Thường dùng/Tìm kiếm), Lọc F3, F12 chưa làm.
