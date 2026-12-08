# Giao diện

Quy tắc ở [nghiep-vu.md](nghiep-vu.md). Màu/chữ theo `ThemeManager`, kích thước nhân DPI, vừa 1366×768.

## 1. Cấu hình hệ thống ▸ "Trạm chế biến"

- Thêm một mục "Trạm chế biến" vào danh sách nhóm bên trái của hộp Cấu hình (`ConfigDialog`).
- Bên phải: lưới Tên trạm | Máy in | Số liên | Đang dùng (thứ tự `THUTU`), dưới là nút **Thêm, Sửa, Xóa, Lên, Xuống, In thử**.
  Nháy đúp dòng = Sửa.
- Hộp "Trạm chế biến" (thêm/sửa): Tên trạm, Máy in (combo máy in Windows của máy này), Số liên (1–5), Đang dùng;
  Lưu / Thoát. Lưu ghi ngay vào file phụ (không chờ nút "Ghi dữ liệu" của Cấu hình).
- In thử: in một phiếu mẫu "IN THỬ — <tên trạm>" ra máy của trạm.
- Dưới lưới một dòng chữ mờ: "Máy in lưu theo tên; các máy order phải có máy in cùng tên."

## 2. Hộp sửa nhóm mặt hàng

- Thêm 2 hàng dưới "Loại đồ": **Trạm chế biến** (combo) và **Thuế suất riêng** (ô tích + ô % bên cạnh, ô % khóa khi
  chưa tích). Combo trạm có thanh Thêm/Tải/Danh mục như các combo danh mục khác (Danh mục = mở Cấu hình ở trang Trạm).
- Hộp cao thêm vừa đủ 2 hàng, không cuộn.

## 3. Hộp In chế biến (F10)

- Bỏ phần gán máy in theo loại đồ / khu vực.
- Danh sách phiếu sẽ in: mỗi dòng một trạm (tên trạm, máy in, số món); trạm lỗi (máy in không có) tô màu cảnh báo.
- Món thuộc nhóm không có trạm: một dòng chữ mờ "N món không thuộc trạm nào, không in".

## 4. Cây chọn món

- `MenuPickerView`: `TreeView` có `ImageList` ảnh vuông 20×DPI px; nhóm không ảnh dùng ô trống trong suốt để chữ thẳng hàng.
- Hàng cây cao đủ ảnh (tối thiểu 24×DPI px).
