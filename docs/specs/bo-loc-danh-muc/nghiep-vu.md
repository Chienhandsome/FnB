# Nghiệp vụ

**[Đã thử]** = bấm thử app gốc 16/12. **[Đề xuất]** = chưa xác minh hoặc bản mới chọn khác.

## 1. Cột đưa được vào bộ lọc

- Cột chữ, cột tham chiếu (ô chọn), cột đúng/sai, cột ngày của bảng chính. Cột số (các loại giá, điểm) và ảnh không có trong hộp **[Đã thử: Mặt hàng, Khách hàng]**.
- Mặt hàng có thêm 3 cột của bảng định lượng: Ghi chú, Mặt hàng, Vật tư **[Đã thử]**. Mặt hàng khớp khi có ít nhất một dòng định lượng khớp **[Đề xuất]**.

## 2. Cách lọc theo loại ô

| Loại | Cách khớp |
|---|---|
| Chữ | chứa chuỗi gõ vào, không phân biệt hoa thường và dấu (gõ "tta" ra "tttâ") **[Đã thử]** |
| Ô chọn | bằng đúng mục đã chọn; mục trống = không lọc. Chọn nhóm cha/thư mục có gồm nhóm con: **[chưa thử]**, đề xuất gồm |
| Đúng/sai | 3 trạng thái: gạch ngang = không lọc (mặc định), tích = chỉ "có", bỏ tích = chỉ "không" **[Đã thử]** |
| Ngày | Từ / Đến, mỗi đầu để trống được; gồm cả hai ngày biên **[Đề xuất]** |

- Lưới đổi ngay khi gõ/chọn, không có nút Áp dụng **[Đã thử]**.
- Các ô lọc **VÀ** với nhau, với nút đang chọn trên cây và với ô Lọc (F3) **[Đề xuất]**.
- Giá trị đang gõ giữ khi tab còn mở; đóng tab mở lại thì về giá trị ban đầu **[Đề xuất]**.

## 3. Giá trị ban đầu

Chỉ ô ngày chọn được **[Đã thử]**: (trống), Hôm nay, Tuần này, Tháng này, Năm nay, 7/15/30/45/90 ngày gần nhất, Tất cả. Cách tính mốc dùng đúng [`bao-cao/moc-ngay.md`](../bao-cao/moc-ngay.md).

## 4. Lưu cấu hình

- Lưu vào `FILTERCONFIG` của `STABLEDESC` (hoặc `SFORM`), đúng XML app gốc đang dùng: mỗi cột một `<Data>` gồm `NAME`, `ID` (cột trong `SCOLUMN`), `SORTORDER`, `VALUE`. Không đổi cấu trúc CSDL.
- Cấu hình là **chung cho mọi máy, mọi tài khoản** và hai app đọc được của nhau **[Đã thử: bấm Chấp nhận thì ghi thẳng `STABLEDESC`]**.
- Dòng cấu hình trỏ tới cột bản mới chưa hỗ trợ: không hiện ô đó, nhưng **giữ nguyên khi ghi lại**.
- App gốc: đóng màn rồi mở lại mới thấy bộ lọc mới (Chiến xác nhận, đã thử). Bản mới: **cập nhật ngay** khi bấm Chấp nhận **[Đề xuất, Q1]**.
- Lưu cấu hình có ghi lưu vết như các sửa danh mục khác **[Đề xuất]**.
