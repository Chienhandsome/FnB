# Brief: Đơn giản hóa Tính lại giá vốn / Xuất lại định lượng
- Spec: `docs/specs/don-gian-gia-von-dinh-luong.md` (ĐÃ DUYỆT 30/11, Q1-Q7 theo đề xuất; chưa code, chưa commit).
- Đã làm: đọc mã gốc `Tính lại giá vốn__12ab9341`, `Xuất lại vật tư__fca03f03`, đối chiếu DB bản chép, so với bản mới đã có trên `origin/main`.
- Phát hiện: mật khẩu gốc = admin + "6666"; gốc báo "xong" cả khi lỗi; để trống ngày thì xóa sạch dòng xuất vật tư.
- Chưa kiểm: chưa chụp/thao tác app gốc; DB mẫu không có hóa đơn nên chưa so số.
