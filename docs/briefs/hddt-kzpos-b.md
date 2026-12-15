# hddt-kzpos-b — Xuất HĐĐT từ hộp Thanh toán (phiếu b)

Spec: `docs/specs/hddt-appfood-kzpos/index.md` §2.5, AC5; §4 Q1 (Chiến chốt 15/12/2026). Issue #131 (đã đóng).

## Đã làm (commit a1c28fb, agy gemini-4-neon-high, 2 vòng)
- Nút "Xuất HĐĐT" + chú thích "Chỉ chọn khi khách cần lấy hóa đơn" ở hộp Thanh toán desktop (ô chọn) và cảm ứng (nút Bật/Tắt). Chỉ hiện khi kết nối hiệu lực của cửa hàng bill đang Bật phát hành, nhà hỗ trợ, chế độ Thủ công. Không có file HĐĐT hoặc lỗi đọc thì ẩn, không chặn thanh toán.
- Người mua (Q1): không gắn khách → hộp người mua trống (Tên đơn vị, MST, Địa chỉ, Email; Đồng ý / Quay lại). Gắn khách đủ thông tin → lấy thẳng từ khách. Gắn khách thiếu thông tin → hộp điền sẵn từ khách, 3 nút Đồng ý / Thanh toán, xuất HĐĐT sau / Quay lại (vòng 2, Chiến đổi yêu cầu). Thông tin nhập thêm chỉ lưu vào file HĐĐT.
- Sau khi thanh toán Ok: từng bill trong PaidBillIds vào HDDT_TUDONG với NGUON=1 (+ NGUOIMUA đã mã hóa), đánh thức hàng đợi. Lỗi đưa vào hàng đợi: bill vẫn đã thanh toán, cảnh báo "Xuất tay ở Danh sách HĐĐT".
- Hàng đợi: dòng NGUON=1 xử lý khi kết nối đang phát hành, kể cả Thủ công; dòng NGUON=0 giữ luật cũ (chỉ Tự động). RunIssueStep dùng người mua đã lưu nếu có.
- Schema file HĐĐT 4→5: HDDT_TUDONG thêm NGUON SMALLINT, NGUOIMUA VARCHAR(2000). Không đụng DATA.FDB.
- fix(claude): using System.Drawing (CS0103); hộp điền sẵn đã đủ thì hiện câu nhắc kiểm lại Tên đơn vị thay câu lỗi cũ.

## Chưa kiểm
- Selftest chưa chạy (8 ca mới trong SelfTest.HddtKzposB.cs, .Flow.cs).
- Ảnh dựng: có nút ở desktop và cảm ứng khi có kết nối Thủ công đang bật; hộp người mua chưa có ảnh (không có mã render).
- Chưa bấm tay trên app.
