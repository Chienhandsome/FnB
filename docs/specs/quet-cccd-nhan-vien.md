# Spec: Quét CCCD cho nhân viên

- Trạng thái: **CHỜ CHIẾN DUYỆT**. Chiến chốt 14/12/2026. Base `b227e5a`.
- Phụ thuộc: `nang-cap-csdl-va-du-lieu-pos-tap.md` (cột `SOCCCD`, `NGAYSINH`, `GIOITINH`, `NGAYCAPCCCD` của `DNHANVIEN`).

## 1. Cách quét (Chiến chốt: mã QR)
- QR trên CCCD gắn chip. Hai nguồn:
  1. **Máy quét mã vạch 2D** (giả lập bàn phím): người dùng bấm nút "Quét CCCD", hộp nhỏ có một ô nhận chuỗi; máy quét gõ chuỗi + Enter.
  2. **Webcam**: trong cùng hộp, nút "Dùng camera" mở luồng camera, giải mã QR. Cần thư viện giải mã QR chạy .NET 4.8 x86 (đề xuất ZXing.Net, giấy phép Apache-2.0; thêm vào bộ cài). Không có camera → ẩn nút.
- Chuỗi QR dạng: `SốCCCD|SốCMNDcũ|Họ tên|NgàySinh ddMMyyyy|Giới tính|Địa chỉ thường trú|NgàyCấp ddMMyyyy` (7 trường, phân cách `|`; trường CMND cũ có thể rỗng). Kiểm lại trên một CCCD thật trước khi chốt, ghi mẫu (đã che số) vào brief.

## 2. Điền vào hộp nhân viên
- `EmployeeEditDialog`: thêm nút **"Quét CCCD"** và các ô **Số CCCD**, **Ngày sinh**, **Giới tính** (Nam/Nữ), **Ngày cấp** (không cuộn dọc; có thể đặt nhóm "Giấy tờ").
- Quét xong: Họ tên → **Tên**, Địa chỉ → **Địa chỉ**, và 4 ô mới. Ô Tên/Địa chỉ đang có chữ khác → hỏi ghi đè một lần. Giới tính "Nam"/"Nữ" → 1/0.
- Chuỗi sai định dạng (không đủ 7 trường, số CCCD không 12 chữ số, ngày sai) → "Mã QR không phải CCCD", không điền gì.
- Gõ tay các ô mới vẫn được. Số CCCD: 12 chữ số hoặc rỗng; **không trùng** giữa nhân viên đang hoạt động (cảnh báo nêu tên nhân viên kia, chặn lưu).
- CSDL không có cột → ẩn nút và 4 ô.

## 3. Riêng tư
- Không gửi dữ liệu CCCD ra ngoài; không lưu ảnh camera; không ghi chuỗi QR vào log/lưu vết (chỉ ghi "đã quét CCCD").

## 4. Nghiệm thu
- [ ] Dán chuỗi mẫu đúng định dạng vào ô quét: điền đủ 6 ô.
- [ ] Chuỗi sai: báo, không điền.
- [ ] Trùng số CCCD với nhân viên khác: chặn lưu, nêu tên.
- [ ] Webcam: quét được CCCD thật (bấm tay, ghi kết quả).
- [ ] Lưu vết không chứa số CCCD.
