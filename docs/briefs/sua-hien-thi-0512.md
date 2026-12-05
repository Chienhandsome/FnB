# Ba lỗi hiển thị (05/12)

- Base: `f4fc0f5`. Đã commit, push `main` (Chiến duyệt 05/12).

## Đã sửa
- Sử dụng dịch vụ, Quản lý bán hàng: màn hẹp hơn 1420 đơn vị thì dùng bố cục gọn (sơ đồ bàn 200, danh sách bill 340, cột chọn món 200, cột số trong lưới món thu lại, nút cột giữa của Sử dụng dịch vụ chữ 9pt); cột "Tên hàng" tối thiểu 96. Màn rộng giữ như cũ, trừ sơ đồ bàn ở Sử dụng dịch vụ chỉ rộng thêm khi bên phải còn đủ 1110 (ở 1536: 426 thay vì 460).
- Báo cáo tự dựng và thanh lọc danh sách bill: nhãn và ô nằm chung khối (`Controls/FilterGroup.cs`), xuống dòng không tách nhau.
- Hộp Cập nhật nhanh: cao hoặc rộng hơn vùng làm việc thì thu cho vừa.

## Đã kiểm
- Build x86 đạt. Selftest 1819/0 (5,4 phút, bản copy CSDL mẫu).
- Đo ở 1093 đơn vị: cột "Tên hàng" ở Sử dụng dịch vụ từ 5 lên 98 px, không còn cuộn ngang lưới món.
- Chụp bằng app ở 125% hai màn bán hàng.
- Đổi rộng ↔ hẹp bằng script: bố cục đổi đúng, nút Xóa giữ chữ đậm.
- Báo cáo 6 ô lọc ở 560, 860, 1093: không khối nào tách nhãn và ô.
- `FitInto` với 1366×768 ở 125%: cao 847 còn 728; 1920×1080 giữ nguyên.

## Chưa kiểm
- Chưa bấm tay.
- Hộp Cập nhật nhanh chưa mở trên màn 1366×768 thật.
- Kéo cửa sổ nhỏ dần mà không đổi chế độ thì khung chia co theo tỉ lệ như cũ; quanh 1420 lưới ở Sử dụng dịch vụ có thể cuộn ngang vài chục px.
- Cửa sổ thấp: cột nút ở Sử dụng dịch vụ vẫn phải cuộn dọc.
