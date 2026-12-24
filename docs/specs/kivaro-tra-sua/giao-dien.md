# Giao diện

Theo style chung Kivaro: nút phẳng, xanh ngọc, nút Xóa đỏ, tiền dạng `12,000`, nút thoát hộp ghi "Đóng". Màu và cỡ chữ lấy từ `ThemeManager`.

## 1. Hộp chọn ly
Mở khi bấm một món gốc, hoặc khi sửa dòng ly.

```
┌ TRÀ SỮA TRUYỀN THỐNG ──────────────────────────────┐
│ Size     [ M 30,000 ]  [■ L 38,000 ]               │
│ Đường    [ 0% ] [ 30% ] [■ 50% ] [ 70% ] [ 100% ]  │
│ Đá       [ Không đá ] [■ Ít đá ] [ Đá thường ]     │
│ Topping  [ Trân châu 5,000    − 2 + ]              │
│          [ Thạch dừa 5,000    − 0 + ]              │
│          [ Pudding 7,000      − 0 + ]              │
│ Ghi chú  [______________________________]          │
│ Số ly  [ − 1 + ]                 Một ly  48,000    │
│ [ Đóng ]                    [ Thêm vào đơn 48,000 ]│
└────────────────────────────────────────────────────┘
```

- Size, đường, đá chọn sẵn mức mặc định: khách uống bình thường thì bấm món rồi bấm Thêm là xong.
- Nhóm bắt buộc mà chưa chọn: tô viền nhóm đó, chưa cho thêm.
- Bấm vào tên topping là thêm một phần. Tới số tối đa thì nút + mờ.
- Topping hoặc size hết hàng, tạm khóa: hiện mờ, ghi "Hết".
- Tiền đổi ngay khi chọn. Sửa ly thì nút ghi "Lưu".
- Nhiều topping: vùng topping tự chia cột, quá nữa mới cuộn riêng vùng đó. Hàng nút dưới luôn thấy.
- **Cảm ứng:** nút cao tối thiểu 48 px ở 100%, dùng bàn phím số cảm ứng có sẵn.
- **Desktop:** cùng thứ tự, gọn hơn. Phím Enter là Thêm, Esc là Đóng.
- Hai hộp dùng chung phần tính giá và kiểm lựa chọn ở Services, không viết hai lần.

## 2. Màn bán
- Danh sách món hiện món gốc thay cho từng mặt hàng size, kèm giá thấp nhất: "từ 30,000". Topping không hiện ở danh sách món.
- Ô tìm món tìm được theo tên món gốc, tên hoặc mã mặt hàng. Quét mã đúng một size thì mở hộp với size đó.
- Dòng ly: dòng trên là tên và size, dòng dưới chữ nhỏ là lựa chọn và topping. Không hiện dòng topping riêng.

**Cảm ứng:** đăng nhập xong vào thẳng đơn mới tại quầy. Thanh trên có "Đơn mới", "Đơn đang chờ (n)", "Sơ đồ bàn".

**Desktop:** màn Sử dụng dịch vụ thêm "Bán tại quầy" và "Đơn đang chờ (n)" cạnh sơ đồ bàn.

"Đơn đang chờ": số đơn, giờ mở, số ly, tổng tiền. Bấm vào để mở lại.

## 3. Tem ly
Khổ 50 × 30 mm (mặc định) và 40 × 30 mm, một tem một nhãn, chữ đen trắng.

```
┌──────────────────────────┐
│ #027              1/3    │
│ TRÀ SỮA TRUYỀN THỐNG (L) │
│ 50% đường, Ít đá         │
│ + Trân châu x2           │
│ Ghi chú: ít ngọt         │
│ 48,000        25/12 14:05│
└──────────────────────────┘
```

- Đơn ngồi bàn: thay `#027` bằng tên bàn.
- Chữ dài thì xuống dòng rồi thu nhỏ. Vẫn không đủ thì cắt ở **ghi chú**, không cắt size, đường, đá, topping.
- Cài đặt nằm trong hộp Cấu hình máy in, theo từng trạm: ra phiếu, tem hay cả hai; khổ tem; máy in tem; nút In thử; tắt được dòng giá.

## 4. Màn "Món trà sữa"
Ở Quản trị, hoặc cạnh Danh mục mặt hàng. Bên trái là danh sách món gốc; bên phải có ba phần:
- **Size:** chọn mặt hàng có sẵn, đặt tên size, size mặc định.
- **Lựa chọn:** tích Đường, Đá.
- **Topping:** tích topping được dùng.

Hai nút phụ: "Các mức đường, đá" và "Danh sách topping". Có "Chép cách khai báo sang món khác" để khỏi làm lại từng món. Size chưa có định lượng thì báo nhẹ "Chưa có định lượng, sẽ không trừ kho", vẫn cho lưu.

Quyền: dùng quyền của Danh mục mặt hàng.
