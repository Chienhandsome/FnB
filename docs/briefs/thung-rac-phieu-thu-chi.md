# Thùng rác phiếu thu, phiếu chi

Spec: `docs/specs/thung-rac-phieu-thu-chi.md` (duyệt 16/12). Code `78884c3` (agy 2 vòng, không sửa tay).

## Đã làm (16/12)
- Cây lý do thu chi có nút "Thùng rác" cuối cây (chỉ khi có quyền Xóa); chọn thì lưới hiện phiếu đã xóa, không lọc ngày và cửa hàng đang chọn.
- Xóa phiếu = chuyển thùng rác (`STATUS = -30`); có Khôi phục (chặn trùng số) và Xóa vĩnh viễn (chỉ quản trị). Phiếu liên kết vẫn chặn.
- Kết quả kinh doanh, Hoạt động trong ngày, Doanh thu, báo cáo SQL công nợ và sổ quỹ loại phiếu đã xóa.

## Còn lại
- Chiến bấm thử trên bản chép CSDL.
- Cây kho ở màn Nhập, Xuất, Chuyển kho, Kiểm kê chưa có nút "Thùng rác".

## Chưa kiểm
- Bấm thử trong app, ảnh màn hình (`--render-screen` không dựng được màn danh sách).
- App gốc có tính phiếu trong thùng rác vào báo cáo hay không.

## Selftest (16/12, `826adc5`)
- 2487 đạt, 9 lỗi; 8 ca thùng rác phiếu đều đạt. 9 lỗi chạy trước ca thùng rác và ở file không đụng tới:
  - 3 lỗi (số phiếu DH26, lịch) do CSDL mẫu `POS TAP/Database/DATA.fdb` có sẵn 2 đơn `DH26/00001-2` (tạo 15/12). Khối lịch dừng sớm nên các ca sau nó chưa chạy.
  - 4 lỗi HĐĐT và 2 lỗi bề rộng nút (Phiếu nhập kho, Phiếu kiểm kê): chưa tìm nguyên nhân.

## Lưu ý
- Vòng 1 bị `Test-AgyScope` chặn vì 3 CSDL ở thư mục chính bị ghi 10:32: do app ở thư mục chính được build và chạy lúc đó, không phải agy. Vòng 2 đạt.
