# Brief: Nhãn tên trường đậm (#7)

Yêu cầu: [yeu-cau-14-12-toi.md](../work/yeu-cau-14-12-toi.md) #7: chỉ nhãn tên trường trước ô nhập, mọi màn/hộp thoại; không đụng lưới, ô nhập.

## Đã làm (Claude, chưa commit)
- Patch `D:\fnb-claude\patches\nhan-dam.patch` (base `f124920`, 6 file, +163/−4).
- `Controls/FieldLabels.cs`: dò nhãn có ô nhập cùng hàng bên phải hoặc ngay dưới (dùng lại `FieldStyle.FindEditor` của nhãn "*"); bỏ qua LinkLabel, nhãn `muted`/`header`.
- Chống cắt chữ: nhãn tự co giãn thì đậm luôn; nhãn cố định độ rộng thì nới (Flow: nới nhãn; bảng: cột AutoSize tự nới, cột Absolute nới nếu bảng có cột Percent bù; đặt tự do: nới sang trái nếu canh phải, sang phải nếu canh trái, chỉ khi không chạm control khác). Không nới được thì giữ chữ thường.
- Gọi ở: mọi `ThemedDialog` (OnShown, sau bố cục), tab màn (`MainForm` khi mở tab lần đầu hiện), tab báo cáo.

## Kiểm
- Build đạt; Test-Rules ĐẠT. Ảnh trước/sau: Sử dụng dịch vụ, Tồn kho, Phiếu nhập, Công nợ KH ban đầu (hộp thoại).

## Còn lại / chưa kiểm
- Nhãn tạo sau khi màn đã hiện (panel dựng muộn, tab con mở sau) không được tô đậm.
- Hộp Tồn quỹ: công cụ chụp không bắt được bước chạy sau OnShown; gọi trực tiếp trên màn thì đậm đủ 3 nhãn. Cần bấm tay.
- Chưa soát hết các màn ở 1366×768.
