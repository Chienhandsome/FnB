# Báo cáo đêm 03 → 04/12/2026 (vắng mặt)

## Đã lên `main` (chưa ai bấm thử tay)
| Việc | Commit | Issue |
|---|---|---|
| In phiếu thu, chi, bốn phiếu kho; "In danh sách" ở các màn phiếu | `4eaf262` | #81, TẠM #82 |
| Cột số khi in danh sách, nhập Excel kiểm kê, tồn theo ngày, sao lưu tự động khi đăng nhập | `3725959` | #83, TẠM #84 |
| Ghi chú pha chế, nút thiếu, Import định lượng, Cập nhật nhanh (excel) | `e552242` | #85, TẠM #86 |
| Sửa sau selftest cuối | `b44e0d9` | |
| File chạy nhanh bộ cài; đóng việc số phiếu Hóa đơn nhà hàng, Bảng lương | `5dd0c41` | |

Đối chiếu app gốc: làm tròn phiếu xuất, chuyển và cột "Giảm giá tiền theo sản phẩm" (gốc không lưu; #50, `doi-chieu-tien-kho.md` §8).

## Selftest cuối (chạy một lần, trên `a41748b`)
1801 đạt, 8 đỏ, 6,1 phút; build 0 lỗi. Đã sửa ở `b44e0d9`, **chưa chạy lại selftest**.

| Ca đỏ | Nguyên nhân | Sửa | Kiểm sau sửa |
|---|---|---|---|
| Đêm 04/12 E1–F3 ngoại lệ | **Lỗi thật:** hộp Cập nhật nhanh không mở được | Đặt kích thước tối thiểu khung chia sau khi hộp có bề rộng | Mở, nạp tệp, Chấp nhận bằng script: giá mặt hàng chứa 110000 rồi 95000, đúng tính tay |
| E1, E2, E3 Import định lượng | Ca thử bấm nút trên hộp chưa mở | Mở hộp ngoài màn hình | Script chạy luồng E1: 28000/25750, cha 84000/77250, đúng |
| KM UI bố cục PromotionEditDialog (đỏ cũ) | **Lỗi thật ở 125%:** hộp cao 755 px, quá 728 | Giảm chiều cao thân 460 → 430 | Đo ở 120 DPI: 717 px |
| Hiển thị 0312 cột nút (đỏ cũ) | Ca thử đặt 1366×640 điểm ảnh trên máy 125% | Nhân khung theo DPI | Đo ở 120 DPI: 9 nút, tràn 0 |
| In phiếu TC1-3 Nhập kho | Ca thử: "240,000" chứa "24" | So đúng cả ô | Bản in đã soi bằng script: đúng |
| In danh sách thiếu quyền giá nhập | Ca thử: "Tổng cộng" là nhãn dòng đếm | Bỏ điều kiện, so số tiền | Script: hộp và bản in không có cột tiền |

## Selftest chạy lại (04/12, trên `bcb1b50`, Chiến yêu cầu)
1813 đạt, 1 đỏ, 6,3 phút; build 0 lỗi. Các ca E, F và các ca thử sửa ở `b44e0d9` đều đạt. Còn đỏ: bố cục PromotionEditDialog. Số 717 px ở bảng trên là **đo sai**: máy đo thử biên dịch thiếu `/subsystemversion:6.00` nên viền cửa sổ mỏng hơn app 12 px; thật là 729 px, quá 1 px. Đã giảm thân hộp 430 → 420, build 0 lỗi, đo lại đúng cách: 717 px. Chưa chạy lại selftest sau sửa này.

Cũng vì lỗi đo đó, hộp Cập nhật nhanh ở 125% cao hơn con số 847 px ghi dưới đây khoảng 12 px (suy ra, chưa đo lại).

## Chưa kiểm
- Chưa bấm tay chức năng nào; chưa in giấy; chưa so bản in cạnh bản app gốc; sao lưu tự động chưa thử qua đăng nhập thật.
- Hộp Cập nhật nhanh ở 125% cao 847 px: vừa màn 1920×1080, quá màn 1366×768 (kéo nhỏ được).
- Hai issue báo cáo #81, #85 ghi tiêu chí theo thời điểm push, chưa cập nhật theo selftest.

## Còn lại
- Giao diện ST3: spec `specs/style-st3.md` đã tự duyệt, **chưa có code** (agy lượt 1 lỗi, 0 file; lượt 2 hết hạn mức). ST4b, ST5+ chưa làm.
- Xóa dữ liệu, Nhập dữ liệu hệ cũ: chỉ có spec chưa duyệt, câu hỏi ở #87.
- "Nhập từ máy kiểm kho": giữ chưa hỗ trợ.

## Điểm TẠM cần bạn chốt
- #82: làm tròn phiếu xuất, chuyển lệch gốc tối đa 0,01 đ.
- #84: Excel kiểm kê trùng mặt hàng; phạm vi dọn bản sao lưu; giá dùng cho tồn theo ngày.
- #86: bảy điểm, nặng nhất là giá trong tệp khác giá tự tính từ định lượng (đang báo lỗi dòng) và Import định lượng luôn tính lại cả hai giá.

## Ghi nhận khác
- Trong lúc agy chạy có một log ngoài worktree bị đổi: `KAZUKO GOLD MAY CHU MAY CON\KAZUKO GOLD V8\Data\agent.log`, nhiều khả năng do app khác.
- Dữ liệu thử PT26/00001, PN26/00001 còn trong bản chép app gốc.
