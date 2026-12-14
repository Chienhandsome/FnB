# Spec: Mã số thuế nhà cung cấp, tự tra thông tin

- Trạng thái: **CHỜ CHIẾN DUYỆT**. Chiến chốt 14/12/2026. Base `b227e5a`.
- Phụ thuộc: `nang-cap-csdl-va-du-lieu-pos-tap.md` (cột `DNHACUNGCAP.MASOTHUE`).
- Không thêm MST vào phiếu nhập kho (Chiến sửa lại ý ban đầu). Hình thức thanh toán phiếu nhập: **gác**.

## 1. Giao diện
- `SupplierEditDialog`: thêm ô **"Mã số thuế"** (ngay sau Tên hoặc trên cùng, theo bố cục hộp; không cuộn dọc). Lưới danh mục NCC: thêm cột "Mã số thuế" (ẩn được qua Cột hiển thị).
- Bên phải ô: chữ trạng thái nhỏ (token màu phụ): "Đang tra...", "Đã điền theo Cục Thuế", "Không tìm thấy MST", "Không kết nối được, nhập tay".

## 2. Tra tự động
- Kích hoạt khi ô MST có **đủ số**: 10 chữ số, hoặc 10 chữ số + `-` + 3 chữ số (chi nhánh). Gõ thêm/bớt thì hủy lần tra cũ. Không tra khi mở hộp sửa với MST đã có (chỉ tra khi người dùng đổi ô).
- MST chi nhánh `xxxxxxxxxx-xxx`: tra theo **10 số đầu** (cơ sở chính), Chiến chốt. Ô MST vẫn lưu nguyên MST chi nhánh người dùng gõ.
- API: `GET https://api.vietqr.io/v2/business/{mst10}` (miễn phí, không khóa). Đã thử 14/12:
  - Thành công: `{"code":"00","data":{"id","name","address","status",...}}`.
  - Không có: `{"code":"51","desc":"Tax not found...","data":null}`.
- Điền: `data.name` → **Tên NCC**, `data.address` → **Địa chỉ**. Ô nào người dùng đã gõ khác rỗng thì **hỏi** "Ghi đè Tên/Địa chỉ đang có bằng thông tin tra được?" (một câu cho cả hai); rỗng thì điền thẳng. `data.status` khác "NNT đang hoạt động" thì hiện cảnh báo ở chữ trạng thái (vd "NNT ngừng HĐ").
- Gọi bất đồng bộ (`HttpClient`, timeout 8 giây, TLS 1.2), không khóa UI; lỗi mạng/timeout → chữ trạng thái "Không kết nối được, nhập tay", **không chặn lưu**.
- Lớp gọi API đặt ở `Kazuko_FnB.Services` (vd `TaxCodeLookupService`), không để trong View. Chỉ gửi MST, không gửi gì khác.

## 3. Lưu
- Lưu `MASOTHUE` đã cắt khoảng trắng; rỗng → NULL. Định dạng sai (không phải 10 hoặc 10-3 chữ số) → chặn lưu: "Mã số thuế phải có 10 số hoặc dạng 10 số-3 số".
- Không bắt buộc, cho trùng (nhiều chi nhánh cùng MST cơ sở). CSDL chưa có cột (không ALTER được) → ẩn ô.

## 4. Nghiệm thu
- [ ] Gõ `0100109106`: điền tên "TẬP ĐOÀN CÔNG NGHIỆP - VIỄN THÔNG QUÂN ĐỘI" và địa chỉ.
- [ ] Gõ `0100109106-001`: điền thông tin cơ sở chính (như trên), ô MST giữ `-001`.
- [ ] Gõ `0000000000`: "Không tìm thấy MST", vẫn lưu được.
- [ ] Rút mạng: báo nhập tay, không treo hộp.
- [ ] MST lưu và hiện lại đúng ở lưới.
