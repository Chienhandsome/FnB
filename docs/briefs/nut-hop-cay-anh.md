# Brief: nút chân hộp bị cắt chữ, ảnh nhóm trên cây danh mục, nút Tổng (13/12/2026)

- Base: `2b603f5`. Chưa commit.
- Nút cắt chữ: `ThemedDialog.CompactFooter` tính thiếu chỗ cho icon (36 → 48px); co hết mà vẫn không vừa thì nới hộp thay vì cắt chữ. `AddButton` cộng 48 thay 44. Hộp dùng CompactFooter: Nhóm mặt hàng, Thanh toán, In bếp, Tạo bảng lương, Ghép TV.
- Ảnh nhóm: `CatalogNode.ImageId` đọc `SIMAGEID` khi bảng nhóm có cột này (`CatalogRepository.ReadTree`); `CatalogView.TreeImages.cs` nạp ảnh thu nhỏ 16px và gán cho nút; `FilterTree.SetNodeImage` / `GetNodeImage` (ảnh riêng ưu tiên hơn icon theo chữ).
- Thêm id chụp `preview.nhommathang` (ScreenFactory).
- Nút Tổng (Chiến tả 13/12: bật/tắt một dòng dưới lưới cộng các cột cộng được): `Controls/GridTotalFooter.cs` (bọc lưới vào khung mới, dòng TỔNG neo đáy, cộng cột decimal/double/float theo định dạng cột, trượt theo cuộn ngang), `Controls/GridTotalToggle.cs` (nút lún khi bật). Chiến bảo làm mọi màn: gắn ở mọi chế độ của màn danh mục chung (CatalogView: mặt hàng, bàn, khách, NCC, kho, cửa hàng, quỹ, voucher, khuyến mại, nhân viên, ca, thưởng phạt, báo sửa, wifi, thẻ trả trước), Khách đặt hàng, Báo giá, Phiếu nhập, Xuất kho, Chuyển kho, Kiểm kê, Phiếu thu/chi, Tạm ứng lương. Không gắn ở màn báo cáo/sửa số đầu kỳ (Tồn kho, Công nợ, Tích lũy, Tồn/Nợ đầu kỳ). `ToolbarFit` đo lại chữ theo font hiện tại, chỉ tính nút đang hiện, lề tối thiểu 6px: thêm nút Tổng không làm nút cuối bị cắt ở Phiếu nhập/Chuyển kho.

## Chưa kiểm
- Đã chụp: hộp Nhóm mặt hàng đủ chữ; cây khu vực có ảnh (bản chép DB, gán ảnh tay cho Tầng 1, Tầng 2).
- Chưa chụp các hộp Thanh toán, In bếp, Tạo bảng lương, Ghép TV sau khi sửa (có thể rộng hơn trước).
- Cây danh mục khác (nhóm mặt hàng, nhóm khách, nhóm NCC, kho) dùng chung code nhưng chưa chụp. Cây ở màn báo cáo, công nợ, đặt hàng chưa hiện ảnh nhóm.
- Dòng Tổng: kiểm phép cộng bằng lưới thử (tiền 10.000 + 123.456 = 133.456; SL 1,5 + 2 = 3,5; cột STT, ô tích không cộng). Ảnh Khách đặt hàng: dòng nằm ngay dưới lưới. Chưa chụp dòng Tổng ở Danh mục bàn (lưới bàn không có cột số nên chỉ có chữ TỔNG), chưa bấm tay.
- Đã chụp thanh nút: mặt hàng, khách, NCC, phiếu nhập, xuất kho, chuyển kho, báo giá, kiểm kê. Chưa chụp: Phiếu thu/chi, Tạm ứng lương, các danh mục còn lại.
- Selftest không chạy.
