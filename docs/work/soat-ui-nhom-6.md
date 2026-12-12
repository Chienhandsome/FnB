# Soát UI nhóm 6: các màn phụ còn lại (12/12/2026)

Base `584f9fe`. Chụp trên màn hình ở 125% (`--render-screen`, `KAZUKO_RENDER_ONSCREEN=1`), ảnh `docs/work/soat-ui/n6-*.png`.
Mức: A = lỗi thấy ngay / hỏng dùng; B = lệch chuẩn đã chốt ở các nhóm trước; C = cần Chiến/sếp quyết hoặc phải xem gốc.

| Mã | Mức | Màn | Lỗi | Hướng sửa |
|---|---|---|---|---|
| ND1 | A | **Đã sửa** (`ActiveControl = _user` để con trỏ vào ô Tài khoản ngay khi mở). Tài khoản người dùng | Mở hộp, ô Nhân viên (trống) tô nguyên dải xanh hệ thống | Không tô chọn chữ khi combo trống / bỏ focus mặc định vào combo |
| NG1 | A | **Đã sửa** (ô Ảnh 170px, hiện đủ "Chọn ảnh"). Nhóm người dùng | Ô Ảnh cụt chữ "Chọ..." (rộng 110px) | Nới ô Ảnh, thu ô Tên cho cân |
| ND2 | B | **Đã sửa** (lề trái 16px). Tài khoản người dùng | Nhãn sát mép trái hộp (không lề) | Lề trái như Đổi mật khẩu (nhóm 4) |
| NG2 | B | **Đã sửa** lề trái + bỏ ":"; ô Tên là TextBox một dòng nên vẫn thấp hơn ô Ảnh, đã canh giữa hàng. Nhóm người dùng | Nhãn sát mép trái; "Ảnh:", "Ghi chú:" có dấu ":" còn "Tên nhóm người dùng" không; ô Tên cao 26 lệch ô Ảnh 32 | Lề trái, bỏ ":", cùng chiều cao |
| CK1 | B | **Đã sửa**: `ToolbarFit.FitLabel` cho nhãn tổng co theo chữ (cắt "…" khi dài), gắn 6 màn danh sách; chuyển kho, xuất kho đủ nút ở 1300px. Quản lý chuyển kho (và xuất kho) | Cửa sổ ~1300px nút cuối vẫn cụt ("Là…") dù đã nén: nhãn tổng bên phải rộng. Máy 1366px sẽ gặp | Khi nén hết vẫn thiếu thì cho nhãn tổng co lại (cắt "…" / xuống dòng) |
| XD1 | B | **Đã sửa** (bản desktop; bản cảm ứng `TouchDataWipeForm` chưa đổi). Xóa dữ liệu | "Xóa dữ liệu trước ngày:", "Mật khẩu:" có ":" | Bỏ ":" |
| KP1 | B | **Đã sửa**. Khôi phục CSDL | "File sao lưu:", "File khôi phục:" có ":" và lẫn "File"/"tệp" | "Tệp sao lưu", "Tệp khôi phục" |
| BQ1 | B | **Đã sửa** (giữ ":" ở các dòng liên hệ dạng "Website: …"). Đăng ký bản quyền | Nhãn có ":" | Bỏ ":" |
| TT1 | B | **Đã sửa**. Thông tin phần mềm | Nhãn có ":" | Bỏ ":" |
| TT2 | C | Thông tin phần mềm | Dòng "Mã đăng ký" hiện "Bạn còn 13 ngày dùng thử." | Xem gốc có ghi vậy không |
| TV1 | C | Thư viện ảnh | Tiêu đề nhóm ảnh ("Số", "Người") màu xanh hệ thống, không theo theme | Phải tự vẽ ListView group; đáng làm không? |
| GC1 | C | Ghi chú nhanh | Nút viết tắt "• DS", "← Lề", "→ Lề"; nút Xóa đỏ đứng đầu thanh | Xem gốc; có thể thêm tooltip/đổi chữ |

## Đạt (không thấy lỗi)
Cấu hình máy in theo khu vực, Ghi chú dòng, Chọn mẫu in, Quản lý kiểm kê (sau ToolbarFit + tiêu đề cây), Công nợ khách hàng ban đầu.

## Thấy thêm
- 4 màn danh sách áp ToolbarFit ở nhóm 5: kiểm kê vừa ở 1300px; chuyển kho cụt như xuất kho (CK1).
