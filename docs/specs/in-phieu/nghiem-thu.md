# Nghiệm thu, kế hoạch, câu hỏi

## Acceptance criteria
- [ ] Cả 23 mẫu dựng được bằng dữ liệu đúng kiểu, không lỗi.
- [ ] Số, tổng tiền, tiền bằng chữ trên bản in bằng phiếu đã lưu.
- [ ] Dòng và thứ tự bằng phiếu; số lượng đúng đơn vị đã chọn.
- [ ] Phiếu chưa lưu hoặc đã xóa không in được, báo một câu rõ.
- [ ] Quyền giá theo Q2. In không ghi CSDL.
- [ ] Mỗi loại một bản so bằng mắt với app gốc.

## Kế hoạch (giao `agy`, một vòng; không chạy selftest)
1. Phiếu thu, chi: đọc dữ liệu ở Data, builder, nút ở hộp; "In danh sách" ở danh sách.
2. Bốn phiếu kho.

## Quyết định (Chiến duyệt 03/12)
| # | Câu hỏi | Đề xuất |
|---|---|---|
| Q1 | (xong 03/12) Mở app gốc đối chiếu | Đã làm |
| Q2 | Không có quyền "Xem giá nhập" thì in phiếu kho thế nào? | Vẫn in, để trống đơn giá, thành tiền, tổng |
| Q3 | Tiền bằng chữ bị lặp "đồng chẵn đồng chẵn" | Sửa còn một lần |
