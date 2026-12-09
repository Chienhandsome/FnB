# Màn hình phụ — giao diện

Mục lục spec: [`index.md`](index.md). Quy tắc nghiệp vụ: [`nghiep-vu.md`](nghiep-vu.md).

## 1. Bố cục màn hình phụ (cửa sổ và web giống nhau)

Màn ngang (16:9), chữ to đọc được từ 1–2 m. Màu theo bảng màu hiện tại của app (cửa sổ dùng `ThemeManager`; trang web nhận màu chính/nền qua `/cd/api/state`), không hard-code.

**Chờ**
```
┌──────────────────────────────────────────────┐
│                 [LOGO]                       │
│            TÊN QUÁN (rất to)                 │
│         Địa chỉ · Điện thoại                 │
│                                              │
│       Xin kính chào quý khách!               │
└──────────────────────────────────────────────┘
```

**Bill** (trái ~62% danh sách món, phải ~38% tổng + QR)
```
┌───────────────────────────┬──────────────────┐
│ [logo] TÊN QUÁN   Bàn 05  │ Tiền hàng  250.000│
│───────────────────────────│ Giảm 10%   -25.000│
│ Món              SL  Tiền │ ───────────────── │
│ Trà sữa trân châu 2 90.000│ TỔNG CỘNG         │
│   ít đá                   │     225.000 (to)  │
│ Combo sáng        1 60.000│ ┌──────┐          │
│   ↳ Bánh mì               │ │ VietQR│ VCB     │
│ [KM] Bánh flan    1      0│ └──────┘ 0123…   │
│ …(cuộn tự động nếu dài)   │ CK: 225.000       │
└───────────────────────────┴──────────────────┘
```
- Danh sách dài hơn màn: tự cuộn chậm từ đầu tới cuối rồi lặp (không có thao tác chạm). Tổng cộng luôn hiện, không cuộn.
- Không có QR thì cột phải chỉ có các tổng, Tổng cộng to hơn.

**Cảm ơn**: lời cảm ơn rất to giữa màn + "Đã thanh toán: 225.000" bên dưới; logo nếu bật.

## 2. Cửa sổ màn hình 2 (máy quầy)

- Không viền, không thanh tiêu đề, phủ kín màn hình được chọn, không lấy focus (không làm mất phím tắt của quầy), không hiện trên thanh tác vụ.
- Tự mở khi đăng nhập vào app nếu `CoManHinhPhu` = 30 **và** máy có ≥ 2 màn hình. Màn hình mặc định: màn đầu tiên không phải màn chính; chọn màn khác ở hộp Màn hình phụ (lưu theo máy trong `customer-display.dat`, theo tên thiết bị màn hình).
- Cắm/rút màn hình khi đang chạy (`SystemEvents.DisplaySettingsChanged`): còn màn 2 thì chuyển sang/đặt lại vị trí, hết màn 2 thì đóng; cắm lại thì mở lại.
- Đóng khi đăng xuất/thoát app. Cờ tắt trong Cấu hình → đóng ngay sau khi Ghi dữ liệu.

## 3. Hộp "Màn hình phụ…" ở máy quầy

Mở từ nút **Màn hình phụ…** trong Quản trị ▸ Cấu hình toàn hệ thống, cạnh nút "Cấu hình máy in…" (chỉ người được vào Cấu hình). Dialog gọn, không cuộn dọc ở 1366×768:

| Nhóm | Ô |
|---|---|
| Nội dung | Câu chào; Lời cảm ơn; Số giây hiện cảm ơn (0–30); 4 ô tích Hiện tên quán / địa chỉ / điện thoại / logo |
| Màn hình 2 | Combo chọn màn hình (liệt kê màn hiện có, ghi độ phân giải); nút **Mở thử** (mở cửa sổ ở trạng thái Chờ 10 giây). Dòng nhắc: "Bật/tắt bằng ô 'Có màn hình phụ' ở nhóm Cảm ứng". |
| Trang web | Ô tích **Bật trang web màn hình phụ**; mã QR + đường dẫn (to, như KDS); nút **Đổi khóa**; lưới thiết bị đã ghép (tên trình duyệt, IP, lần cuối hỏi) + nút **Thu hồi**; nút **Mở trên máy này**. Máy chủ LAN chưa cài mạng → hiện nhắc như KDS ("Chưa cài đặt mạng… Bấm 'Cài đặt mạng'"). |
| Cây hiển thị giá | Chỉ đọc 3 khóa §1.1 (bật/cổng/kiểu) + nút **Thử cây giá** (ghi `KAZUKO` / `123.456` hoặc `123.456` kiểu 1 dòng; lỗi cổng thì báo rõ ở đây — nơi duy nhất báo lỗi COM). |

Nút: **Ghi** (primary), **Thoát** (hỏi nếu chưa ghi). Hộp thoại theo theme, nút theo style Chiến chốt.

## 4. Ô cấu hình có sẵn

Không đổi: các ô `CoManHinhPhu`, `LogoManHinhPhu` (nhóm Cảm ứng), `CoCayHienThiGia`, `CongSuDung`, `CayHienThiGia1Dong` (nhóm Thiết bị khác) vẫn sửa ở Cấu hình toàn hệ thống như hiện nay.
