# Tự in chế biến (tu-in-che-bien)

Spec: [docs/specs/tu-in-che-bien/index.md](../specs/tu-in-che-bien/index.md). Issue: https://github.com/Chienhandsome/FnB/issues/119

## Đã làm
- Commit `07cb745` (base `6a6690d`), 22 file, agy viết, Claude đọc hết diff.
- Máy bàn: đếm ngược + thanh tiến trình (`ServiceOrderView.AutoKitchenPrint.cs`), ép in trước đổi bàn, tải lại, thanh toán, chuyển/gộp bàn, rời màn.
- Cảm ứng: in khi Đóng cửa sổ, Esc, và trước hộp thanh toán; lỗi thì mở hộp "In chế biến".
- Build 0 lỗi, 0 cảnh báo mới; Test-Rules đạt.

## Chưa kiểm
- Selftest chạy 11/12 trên `main` `1d1a49c` (bản sao CSDL): 2026 đạt, 0 lỗi, gồm 10 ca "Tự in chế biến"; máy in trong ca kiểm là máy in giả.
- Chưa test tay, chưa in máy thật, chưa nhìn thanh tiến trình trên màn hình.

## Còn / lưu ý
- Câu hỏi mở của spec: 0 giây thì in ngay sau mỗi thay đổi; app gốc máy bàn có vẻ chỉ in lần đầu, chưa xác minh.
- Ô cấu hình đã có sẵn: Cấu hình toàn hệ thống, nhóm "In HĐ và in chế biến" (kiểm 11/12 bằng CSDL và ảnh màn; câu "chưa có ô" trước đây sai). CSDL mẫu đang bật sẵn, chờ 10 giây.
- Gửi bếp từ xa: nếu từ 2 lỗi ghi phiếu cùng lúc, câu báo có thể lặp dòng (đọc code, chưa thử).
- Kiểm phạm vi chặn 1030 file ngoài worktree bị xóa: Chiến xác nhận đã gỡ Kazuko ERP và KAZUKO FnB trong lúc agy chạy.
