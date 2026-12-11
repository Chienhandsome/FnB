# Nút bánh răng: "Thiết lập cột hiển thị"

- Trạng thái: **ĐÃ DUYỆT** (Chiến, 11/12/2026: làm y hệt cả hộp).
- Nguồn: mã `ColumnChooser`, `TSGrid`, `TSGridCell`, `ColorChooser` trong `No1Lib.Sys.Ts.DLL` của app gốc; ảnh
  `banh-rang-cot.jpg`, `banh-rang-dinh-dang.jpg`; file `Data\tsgrid.dat` của app gốc.

## 1. Phạm vi
Năm lưới: Khu vực, Bàn, Nhóm món, Món, Dòng hóa đơn. Mỗi lưới có nút bánh răng ở góc dưới phải, cùng cột nút lật trang.
Chưa làm: lưới của hộp Đang mở, Thống kê, Tìm món (làm sau).

| Lưới | Dòng × cột mặc định | Cột (trái / phải) |
|---|---|---|
| Khu vực | 5 × 1 | trái: Khu vực |
| Bàn | 5 × 3 | trái: Bàn |
| Nhóm món | 8 × 1 | trái: Nhóm |
| Món | 8 × 2 | trái: Mặt hàng; phải: Giá bán |
| Dòng hóa đơn | 6 × 1 | trái: Đơn giá, Số lượng, Tên hàng, Ghi chú, Giảm giá %, Thành tiền |

Gốc còn "Từ giờ", "Đến giờ" ở dòng hóa đơn: bỏ (không làm tính giờ). Mặc định phải giữ đúng hình hiện tại của bản mới;
chỉ đổi khi người dùng bấm Cập nhật.

## 2. Hộp (toàn màn hình, như ảnh gốc)
- Trái "CÁC CỘT KHÔNG SỬ DỤNG", phải "CÁC CỘT SỬ DỤNG"; giữa: `THÊM >>`, `<< XÓA`, `<< XÓA HẾT`; mép phải: `LÊN`,
  `XUỐNG`. Dưới: `ĐỊNH DẠNG`, `CẬP NHẬT`, `THOÁT`.
- Nút chỉ bật khi dùng được (đã chọn cột; không lên ở đầu, không xuống ở cuối).
- `ĐỊNH DẠNG` bật/tắt phần định dạng: ô xem trước; `CĂN TRÁI`, `CĂN PHẢI`, `ĐẬM`, `NGHIÊNG`, `CỠ CHỮ: n`, `MÀU CHỮ`,
  ô "Tiêu đề viết tắt" kèm bàn phím; hàng dưới `SỐ CỘT: n`, `SỐ DÒNG: n`, `MÀU Ô`, `HIỆN TIÊU ĐỀ`.
- `CỠ CHỮ`: nhập số; <= 5 thì báo "CỠ CHỮ PHẢI > 5". `ĐẬM`, `NGHIÊNG`: đặt kiểu chữ đó (thay kiểu cũ, không tắt lại
  được, như gốc).
- `MÀU CHỮ`, `MÀU Ô`: hộp 48 màu của gốc và nút Thoát. Màu (theo thứ tự): 400040, 000040, 004040, 004000, 404000,
  804040, 400000, 800080, 000080, 008080, 008000, 808000, 804000, 800000, C000C0, 0000C0, 00C0C0, 00C000, C0C000,
  C04000, C00000, FF00FF, 0000FF, 00FFFF, 00FF00, FFFF00, FF8000, FF0000, FF80FF, 8080FF, 80FFFF, 80FF80, FFFF80,
  FFC080, FF8080, 000000, 404040, 808080, C0C0C0, E0E0E0, FFC0FF, C0C0FF, C0FFFF, C0FFC0, FFFFC0, FFE0C0, FFC0C0, FFFFFF.
- `CẬP NHẬT`: cột sử dụng trống mà còn cột không dùng thì báo "MỜI BẠN CHỌN CỘT HIỂN THỊ". `THOÁT` bỏ mọi thay đổi.

## 3. Vẽ ô theo thiết lập
- Cột căn trái xếp chồng từ trên xuống ở phần trái; cột căn phải xếp chồng ở phần phải (rộng theo chữ dài nhất, không
  quá nửa ô). Không có cột phải thì chữ trái căn giữa.
- Hiện tiêu đề: "Tiêu đề: giá trị", dùng tiêu đề viết tắt nếu có.
- Chữ không đủ chiều cao thì thu nhỏ; quá dài thì cắt có "…".
- `MÀU Ô` chỉ thay màu nền mặc định. Màu theo trạng thái hoặc dữ liệu (bàn đang dùng, màu nhóm/món, đang chọn, dòng
  đã in...) giữ nguyên. Kiểu nút nổi 3D giữ nguyên.
- Số cột, số dòng: từ 1 đến 20 (gốc không chặn trên; chặn để không vỡ màn).

## 4. Lưu
Theo từng máy, một file trong thư mục cấu hình của app (cạnh `settings.txt`), không ghi CSDL. Mỗi lưới lưu: số dòng,
số cột, màu ô, hiện tiêu đề; mỗi cột: tên trường, căn, hiện, thứ tự, màu chữ, đậm, nghiêng, cỡ, tiêu đề viết tắt. File
hỏng hoặc thiếu thì dùng mặc định. Không đọc `tsgrid.dat` của app gốc.

## 5. Nghiệm thu
- Chưa đổi gì: năm lưới hiện như trước.
- Đổi số dòng/cột, cột, định dạng, màu rồi Cập nhật: lưới đổi ngay, tắt mở lại app vẫn giữ.
- Thoát: không đổi gì. Ẩn hết cột: bị chặn.
- Chỉ đổi cách hiển thị: thêm món, chọn bàn, số tiền trên dòng không đổi.
