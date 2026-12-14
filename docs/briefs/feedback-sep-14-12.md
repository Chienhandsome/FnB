# Brief: Feedback sếp 14/12/2026 (soạn spec để bàn giao)

Base `b227e5a`. Chưa commit (Chiến chưa bảo).

## Đã làm
- Hỏi Chiến hết câu nghiệp vụ cho 23 ý của sếp (20 ý đầu + 3 bổ sung).
- Bảng ý → spec, chốt, thứ tự làm: `docs/work/feedback-sep-14-12.md`.
- 12 spec mới trong `docs/specs/` (đều CHỜ CHIẾN DUYỆT), dòng mới ở `QUEUE.md`.
- Đo trên bản chép DEMO.FDB (32-bit PowerShell + FirebirdClient của bin/Debug): `DNHACUNGCAP` không có cột MST, `DNHANVIEN` không có cột CCCD/ngày sinh/giới tính; không bảng D* nào có `STATUS = -30`; danh sách cột tham chiếu `DDONVITINHID`.
- Thử API `api.vietqr.io/v2/business/{mst}` với MST công khai: chạy, kết quả ghi trong `mst-nha-cung-cap.md`.
- Memory: thùng rác có lại (đảo chốt).

## Không làm
- Trang chủ, ảnh login: Chiến tự làm. HTTT phiếu nhập: gác.
- Tách bàn: spec `tach-ban.md` dựa trên khám phá KZPOS Chiến gửi (chép vào `docs/reference/`).

## Chưa kiểm
- Chưa mở app gốc: thùng rác, ĐVT, âm kho theo kho, trả nợ NCC (spec ghi rõ việc đối chiếu).
- Nghi vấn Từ xa (tường lửa profile Public, card ảo) mới từ đọc code.
- Chưa sửa `CLAUDE.md` câu "không đổi cấu trúc DATA.FDB": cần diff cho Chiến.
