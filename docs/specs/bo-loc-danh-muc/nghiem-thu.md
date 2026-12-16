# Nghiệm thu, kế hoạch, câu hỏi mở

## Acceptance criteria (đợt 1)

- [ ] Ba màn Mặt hàng, Khách hàng, Nhà cung cấp có nút bánh răng ở tiêu đề panel cây.
- [ ] Mở bản CSDL đã cấu hình bằng app gốc: bản mới hiện đúng các ô, đúng thứ tự.
- [ ] Hộp thiết lập chỉ liệt kê cột đúng loại ở nghiệp vụ §1; Thêm, Xóa, Lên, Xuống đúng.
- [ ] Chấp nhận: ô lọc đổi ngay; mở app gốc trên cùng CSDL thấy đúng cấu hình đó. Đóng: không ghi gì.
- [ ] Gõ "tta" ở Tên mặt hàng ra "tttâ"; xóa chữ thì danh sách đầy lại.
- [ ] Ô đúng/sai đủ 3 trạng thái, đúng kết quả.
- [ ] Ô ngày (Ngày sinh khách hàng) lọc đúng ở hai ngày biên; giá trị ban đầu được điền khi mở màn.
- [ ] Lọc ô + nút cây + F3 cùng lúc ra giao của cả ba.
- [ ] Cột chưa hỗ trợ trong cấu hình không bị mất sau khi ghi lại.
- [ ] Không xóa được hay sửa được gì thêm so với quyền hiện có.

## Kế hoạch implement (đợt 1, giao agy)

1. Domain/Data: đọc và ghi `FILTERCONFIG` của `STABLEDESC` (tận dụng `AutoReportXmlParser`), lấy danh sách cột lọc được từ `SCOLUMN`.
2. Data: câu nạp danh sách trả thêm giá trị các cột lọc; định lượng nạp riêng.
3. UI: control khung ô lọc và hộp thiết lập **tách file mới** (không nhét vào `CatalogView.cs`, đã hơn 2.000 dòng), ghép vào lọc lưới hiện có.
4. Kiểm: build + `Test-Rules.ps1`; so tay với app gốc trên bản chép. Selftest chỉ chạy khi Chiến đồng ý.
5. Sửa câu "bỏ bánh răng" ở `danh-muc-mat-hang.md`.

Không migration.

## Rủi ro

- Ghi sai XML làm app gốc lỗi màn đó: phải thử mở lại bằng app gốc trên bản chép.
- Lọc trên dữ liệu đã nạp: nhiều mặt hàng thì cần đo độ trễ khi gõ.
- Working tree hiện còn nhiều thay đổi chưa commit: phải rõ base trước khi giao việc.

## Câu hỏi mở (kèm đề xuất)

- **Q1.** Chấp nhận xong cập nhật ngay, hay giữ như gốc (đóng màn mở lại)? Đề xuất: cập nhật ngay.
- **Q2.** Ai được bấm bánh răng? Cấu hình là chung cho cả quán. Đề xuất: người có quyền Sửa của danh mục đó; người chỉ Xem vẫn dùng ô lọc.
- **Q3.** Làm đợt 1 trước rồi tới đợt 2, 3? Đề xuất: đúng vậy.
