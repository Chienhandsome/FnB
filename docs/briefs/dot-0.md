# Đợt 0: làm nền

03/12/2026. Base `53d57db`.

## Đã làm
- Build và selftest trên bản chép `POS TAP/Database/DATA.fdb`: 1733 đạt, 1 đỏ (KH §6, `openMs=1410`, ngưỡng 1000).
- `checklist-bam-thu.md`: mục bấm thử xếp theo luồng.
- Sửa mở màn chậm (`specs/hieu-nang-tab-duoi.md`), **commit `b656b26`**: agy 1 vòng; Claude sửa một chỗ trong `DetailTabsHost.Attach` (tab đứng sẵn phải dựng lưới ngay).

## Đã kiểm
- Build đạt, số cảnh báo khi rebuild bằng bản trước (51/51).
- 14 danh sách tab (admin và không admin) giống hệt bản trước.
- 8 ảnh màn (1366×640, ngoài màn hình) giống từng điểm ảnh đã lấy mẫu so với bản trước.
- `LoadTabs` trước → sau: khách hàng 453/192 → 335/93 ms (lần đầu/lần sau), bàn 602 → 76 ms, nhà cung cấp 352 → 73 ms.
- Mở màn (script, bản chép CSDL ít khách): khách hàng 1150 → 697 ms, bàn 1967 → 897 ms, phiếu xuất 1068 → 606 ms.

## Soát ảnh (sau `b656b26`)
- Dựng 227 mục (menu và hộp `preview.*`) trên bản copy CSDL ít dữ liệu: không màn nào ném lỗi hay bật hộp thông báo; mục không có màn là dấu ngăn, lệnh hoặc mục tạm đã biết.
- Đã xem ảnh thu nhỏ của các màn; lỗi hiển thị ghi ở `viec-con-lai.md` §3.

## Còn
- Ba lỗi hiển thị ở `viec-con-lai.md` §3.

## Chưa kiểm
- Không chạy selftest: ca KH §6 (1.000 khách) và các ca mới trong `SelfTest.DetailTabs.cs` chưa chạy lần nào; dồn vào lần selftest cuối.
- Chưa bấm tay. Chưa đo bản trước tab dưới.
- Ảnh soát chụp ở một kích thước, báo cáo xem ở cỡ rất nhỏ; chưa soát hộp sửa mở từ trong màn.
