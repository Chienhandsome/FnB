# Brief: Sửa nhỏ feedback sếp 14/12 (S1–S9)

Spec: [fb1412-sua-nho.md](../specs/fb1412-sua-nho.md) (ĐÃ DUYỆT 14/12, commit 64d0144).

## Đã làm
| Mục | Ai làm | Ở đâu |
|---|---|---|
| S1 Đăng nhập không lộ desktop | Claude | patch `s1-dang-nhap-khong-lo-desktop.patch` (chưa commit) |
| S2 Enter sang ô tiếp | Claude | patch `s2-enter-sang-o-tiep.patch` (chưa commit) |
| S3 | agy (neon-medium, 312 s, 1 vòng) | main `3a4d240` |
| S4 | agy (neon-high, 551 s, 1 vòng) | main `71d693f` |
| S5 Tách nghìn lúc gõ | Claude | patch `s5-tach-nghin-luc-go.patch` (chưa commit) |
| S6 Nút xóa trên cây | agy (neon-high, 677 s, 1 vòng) | main `8e156fa` |
| S7 Ô nhập trên lưới nổi bật | agy (neon-high, 640 s, 1 vòng) | main `23c571a` |
| S8 Ô bàn cố định 120×90 + tổng tiền | agy (neon-high, 467 s, 1 vòng) | main `63d84c0` |
| S9 Nút Từ xa ở thẻ HĐĐT | agy (neon-high, 261 s, 1 vòng) | main `1d2e9e5` |

## Kiểm
- Mỗi mục: build MSBuild đạt, Test-Rules ĐẠT, đọc hết diff agy, chụp `--render-screen`. Không chạy selftest.
- S7: ảnh phiếu nhập/xuất chỉ thấy lưới chỉ đọc không đổi; lưới dòng phiếu trống nên chưa thấy ô nhập trên ảnh.
- S8: ảnh Sử dụng dịch vụ thấy ô bàn có tổng tiền dưới tên. Màn cảm ứng dùng lưới riêng (`TouchGridTile`) nên chưa áp.

## Còn lại / chưa kiểm
- S9: chưa chụp trang chủ; bấm tay thẻ HĐĐT → Từ xa mở tab.
- S7: bấm tay một lưới nhập (Thêm nhanh bàn, chi tiết phiếu nhập) xem nền ô sửa và viền khi gõ; đổi bảng màu lúc chạy.
- S8: kiểm ở 1280 / 1366 / 1920; tên bàn dài cắt "...". Màn cảm ứng chưa làm.
- Lần 1 chạy S7, kiểm phạm vi agy chặn vì một file rỗng `DebtListView.cs` do Claude ghi nhầm vào thư mục chính; đã xóa, kiểm lại ĐẠT.
