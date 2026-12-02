# Brief: Ghi chú dòng món (nút Ghi chú, F2)

- Spec: `docs/specs/ghi-chu-dong-mon.md` (duyệt 02/12). Code: `e165763` (Claude viết trực tiếp, agy hết hạn mức).
- Đã làm: hộp thoại `LineNoteDialog` (ô nhập tối đa 255 ký tự + cây `DGHICHUPHACHE` từ `LineNoteRepository`) thay `PromptDialog` ở Dịch vụ (`ServiceOrderView`) và Quản lý bán hàng (`SalesManageView`). Nhãn nút "Ghi chú (F2)", nút rộng theo chữ. Thêm màn chụp thử `preview.linenote`.
- Khác bản cũ: OK với ô rỗng nghĩa là xóa ghi chú (trước đây báo "chưa nhập nội dung").
- Selftest 1689 → 1690, 0 lỗi (GC-1..3). Ảnh hộp thoại hai theme đã gửi Chiến, duyệt.
- Chưa làm: màn quản lý danh mục Ghi chú pha chế (Chiến chốt để sau); bảng trong DB mẫu đang rỗng nên cây chỉ thử bằng dữ liệu chèn trong selftest. Chưa kiểm cột `ITEMTYPE` (thư mục/mục) vì không có dữ liệu thật: hiện coi mọi nút như nhau, bấm vào đâu cũng điền chữ.
- Chưa thử bằng tay gõ bàn phím thật, bấm đúp trên cây.
