# Brief: Đăng nhập chọn cửa hàng mặc định đúng spec

- 16/12/2026, base `a2c5d19`. Patch `dang-nhap-cua-hang.patch`, đã apply vào thư mục chính và build đạt, commit cùng brief này.
- Lỗi: màn Truy cập nhanh ghi "Chưa gắn cửa hàng" khi Admin không có dòng `TNGUOIDUNGTHEOCUAHANG`.
  `LoginService` dùng `UserRepository.GetStores` (không có nhánh Admin), trái `danh-muc-cua-hang/nghiep-vu.md` §3.
- Sửa: đăng nhập dùng `StoreRepository.LoadSessionStores` (cùng luật lúc nạp lại phiên); bỏ `GetStores`.
- Đổi hành vi: Admin nhận cửa hàng đầu theo `SORTORDER`, các màn Tồn kho/Kiểm kê/Tồn đầu lấy kho mặc định
  của cửa hàng đó. User thường: bỏ cửa hàng đã ngừng, chọn theo thứ tự gán thay vì theo tên.
- Đã kiểm: MSBuild ĐẠT trên worktree sạch, Test-Rules ĐẠT, `git apply --check` ĐẠT.
- Chưa kiểm: chạy app, đăng nhập thật. Không chạy selftest.
- Thay ghi chú ở `o-thong-ke-trang-chu.md` mục "Kiểm lại 08/12" (nguyên nhân "—").
