# POS cảm ứng — giao diện

Màu theo bảng màu đang chọn (mặc định Kivaro, từ 24/12/2026, thay cho màu bản gốc), khai báo ở `Theme/TouchPalette.cs`; màn hình không ghi màu cứng.
Quy ước: xanh ngọc = thao tác thường, xanh lá = thanh toán/đồng ý, đỏ = hủy/xóa, xám = đóng/thoát, tím = in tạm tính (bảng màu Tím Oải Hương dùng cam để không lẫn với bàn có khách).
Co giãn theo độ phân giải; không có thanh cuộn kiểu Windows, cuộn bằng thanh to hoặc vuốt.

## G1. Đăng nhập
Tài khoản, mật khẩu, nút gọi bàn phím ảo, "Ghi nhớ mật khẩu", "Tự động đăng nhập", Đăng nhập, Nhập lại,
nút tắt, phiên bản và tên CSDL. Ba kiểu nhập của gốc (mã PIN, mật khẩu, thẻ): mốc 1 chỉ làm mật khẩu.

## G2. Sơ đồ bàn
- Nền sáng. Lưới bàn 3 cột, ô lớn: xanh ngọc = có khách, tím = đã in tạm tính, trắng = trống.
- Cột phải: tên người dùng; nút khu vực (màu `DKHUVUC.MAUSAC`); Đang mở, Thống kê, Đóng, Đăng xuất.
- Tự làm mới 20 giây.

## G3. Gọi món (mở khi chạm bàn)
Bốn vùng từ trái sang:
1. Cột nút: Hủy hóa đơn (trên cùng); Giảm giá, Chuyển bàn, Gộp bàn, Chế biến, Thanh toán, Đóng cửa sổ (dồn dưới).
2. Hóa đơn: Ngày, Số, Bàn, Số khách, Khách hàng; danh sách món (SL, tên, thành tiền, % giảm); Tiền hàng,
   Giảm giá (% và tiền), Tổng cộng.
3. Cột nhóm món (màu `DNHOMMATHANG.MAUSAC`), nút Tìm kiếm ở đáy.
4. Lưới món 2 cột: tên và giá, màu `DMATHANG.MAUSAC`.

Chạm một dòng món: dòng tô vàng, hiện 4 nút `+`, `-`, `Xóa`, `Khác` đè lên đầu vùng hóa đơn.
Nút ẩn/hiện theo cấu hình như gốc (Đồ ăn/Đồ uống/Đồ khác/Dịch vụ, Tách bàn, Ghi dữ liệu, Kiểm đồ).

## G4. Sửa dòng ("Khác")
Trái: số lượng ban đầu, `+1..+4`, `-1..-4`, `+ Số khác`, `- Số khác`.
Phải: Đổi giá, Chuyển hóa đơn, Đặt số lượng, Sửa ghi chú, Giảm giá, Hủy bỏ.

## G5. Bàn phím số
Hộp giữa màn: ô giá trị, xóa lùi, `0-9`, `.`, `000`, đồng ý, hủy bỏ.

## G6. Tìm món
Trên: lưới kết quả 4 cột (tên, giá). Dưới: ô nhập và bàn phím QWERTY, Space, Xóa, Hủy bỏ.

## G7. Giảm giá theo nhóm
Bốn ô %: Đồ ăn, Đồ uống, Dịch vụ, Đồ khác; Thực hiện, Hủy bỏ.

## G8. Xác nhận thanh toán
- Trái: mệnh giá 10.000, 20.000, 50.000, 100.000, 200.000, 500.000, 1.000.000.
- Giữa: Nợ cũ, Tiền hóa đơn, Tổng cộng (nền đậm nhất), Khách đưa (có nút xóa lùi), Thẻ ATM/Visa, Thẻ trả trước, Trả lại.
- Phải: bàn phím số; In tạm tính, Đóng bill và in, Đóng bill không in, Hủy bỏ.

## G9. Chọn bàn (chuyển/gộp)
Như G2, nền xanh ngọc đậm để phân biệt với sơ đồ bàn, cột phải: khu vực, Làm mới, Hủy bỏ.

## G10. Mốc 2
Đang mở: tiêu đề "Danh sách các hóa đơn chưa thanh toán", ô 2 cột (bàn, tiền), nút Đóng.
Thống kê: tổng theo hình thức, tab Hóa đơn/Thu chi/Mặt hàng, chi tiết bên phải, In báo cáo kết ca, In lại, Thoát.

## G11. Nút bánh răng: "Thiết lập cột hiển thị"
Chi tiết: [banh-rang.md](banh-rang.md).

Mỗi lưới cảm ứng có một nút bánh răng cạnh nó. Hộp gồm: cột không dùng / đang dùng (Thêm, Xóa, Xóa hết,
Lên, Xuống), Cập nhật, Thoát; nút **Định dạng** mở thêm: căn trái/phải, đậm, nghiêng, cỡ chữ, màu chữ,
tiêu đề viết tắt, **số cột**, **số dòng**, màu ô, hiện tiêu đề.

| Lưới | Số cột × dòng đang đặt (bản chép) | Trường hiển thị |
|---|---|---|
| Khu vực | 1 × 5 | Khu vực |
| Bàn | 3 × 5 | Bàn |
| Nhóm món | 1 × 8 | Nhóm |
| Món | 2 × 8 | Giá bán, Mặt hàng |
| Dòng hóa đơn | 1 × 6 | Đến giờ, Từ giờ, Đơn giá, Số lượng, Tên hàng, Ghi chú, Giảm giá %, Thành tiền |

Thiết lập là của từng máy; bản mới lưu ở file cấu hình, không đổi CSDL. Hộp Đang mở, Thống kê, Tìm món cũng
có bánh răng, chưa bấm thử.

## Chưa xem trên app gốc
Hủy hóa đơn, ghi chú, đổi giá, giảm giá dòng, chuyển hóa đơn, in chế biến, gộp bàn. Xem trước khi làm từng hộp.

## Kiểu nút nổi 3D (Chiến duyệt 11/12, phương án A)

Khác bản gốc về kiểu vẽ, giữ nguyên bố cục. Nút, ô món, ô bàn, nút lật trang: viền sáng theo màu
của chính nó, cạnh dưới đậm, bóng mềm, bấm thì lún; ô đang chọn viền vàng dày. Dòng món, dòng bảng giữ phẳng. Khung
hóa đơn và ô tổng tiền có viền, bóng nhẹ. Vẽ chung ở `Touch/Touch3DSurface.cs`.