# Soát các mục mức C của 6 nhóm (12/12/2026)

Base `12f3a58`. Tra lại các mục C trong `docs/work/soat-ui-nhom-1..6.md` bằng spec, mã xuất từ gốc (`POS_TAP_SRC_EXPORT`), chuỗi trong binary và `DATA.FDB` gốc (chỉ đọc).
Lưu ý: nhiều chuỗi giao diện của gốc nằm trong `Application.exe`/`No1Lib` dạng không tra thẳng được; "không thấy trong gốc" chỉ là gợi ý, không chắc chắn.

## 1. Giữ nguyên: đúng spec hoặc theo gốc (10)
| Mã | Mục | Căn cứ |
|---|---|---|
| D5 | "Import định lượng", "Thêm excel", "Xuất excel" | Có trong `DATA.FDB`/`No1Lib.Sys.DLL` gốc; spec `cap-nhat-nhanh-va-dinh-luong`, `danh-muc-ban-khu-vuc` Q16 |
| P3 | Phiếu nhập: lọc kho bằng ô và cây | Bố cục gốc (cây kho + ô lọc) |
| K6 | Phiếu xuất có ô Nhà cung cấp | Spec `phieu-xuat-chuyen-kho`: dùng cho xuất trả hàng |
| U2 | Biểu tượng nhóm người dùng khác nhau | Là ảnh người dùng chọn từ thư viện ảnh (dữ liệu) |
| CB3 | Hóa đơn hủy mở ra ngày để trống | Spec `danh-muc-hoa-don-huy` như gốc |
| IS3 | Khối tổng Thống kê mặt hàng bán viết "0 (Tổng tiền lãi bán hàng)" | Có trong `layout.xml` gốc |
| ID1 | Cột Ghi chú đầu lưới, cột Bảo hành / Mã sẵn có | Có trong mã gốc phiếu nhập, tồn đầu; ẩn được qua Cột hiển thị |
| TT2 | "Mã đăng ký: Bạn còn N ngày dùng thử" | Spec `ban-quyen-thong-tin` |
| GC1 | Ghi chú nhanh: Xóa đứng đầu, nút "• DS", "← Lề" | Spec `ghi-chu-nhanh` theo ảnh gốc; nút đã có tooltip |
| H7 | Hộp thanh toán hiện ô Tài khoản khi chưa có tài khoản | Spec thanh toán §3.7 (nghiệp vụ tiền: không tự đổi) |

## 2. Đề xuất sửa: giao diện thuần, không đụng nghiệp vụ (17)
| Mã | Mục | Hướng sửa / Trạng thái |
|---|---|---|
| M7 | Nút "Tắt tất cả" tab | "Đóng tất cả" (không thấy chữ này trong gốc) **Đã sửa** |
| L5 | Đăng nhập: "TẠO DATA", "CHỌN DATA" | "TẠO CSDL", "CHỌN CSDL" (không thấy trong gốc) **Đã sửa** |
| S8 | Cột "Đ giá", "T tiền" | Khung đủ rộng thì ghi "Đơn giá", "Thành tiền"; khung hẹp giữ viết tắt (spec ghi gốc viết tắt) **Đã sửa** (`CompactSalesColumns` đổi tiêu đề theo chế độ) |
| S7 | Chú thích màu bàn xuống 3 dòng, "Trống" lẻ | Xếp lại cho đủ 1–2 dòng đều **Đã sửa** (lưới cột đều, 6 mục chia 3+3 / 2+2+2) |
| E5 | Hộp nhỏ có nút phóng to, hộp khác không | Đồng nhất: hộp nhập liệu không có phóng to/thu nhỏ **Không sửa**: hộp phiếu có lưới (nhập/xuất kho, báo giá) cần phóng to khi nhiều dòng; hộp Mặt hàng/Phiếu thu ít ô nên cố định là hợp lý |
| H8 | Thanh toán: khoảng trống dưới "Trả lại" | Thu khoảng trống **Đã sửa** (bớt 20px) |
| K9 | Cột "Tồn 2 ĐVT" luôn trống | Ẩn cột khi không có mặt hàng 2 ĐVT **Đã sửa** |
| N1 | Công nợ: lưới tràn ngang, cột Tên/Địa chỉ rộng thừa | Cột Tên lấp phần dư, thu Địa chỉ **Đã sửa** (Tên tối thiểu 140, Địa chỉ 170) |
| N2 | Công nợ: viền cam đôi trong tab | Bỏ viền lưới trong tab **Đã sửa** |
| Q4 | Quỹ: 4 ô số liệu lẫn nền; cảnh báo chữ xám nhỏ | Nền thẻ nhạt, cảnh báo màu Warning **Đã sửa** (viền ô số liệu, cảnh báo màu Warning) |
| R5 | Tiêu đề cột "Ngày" căn phải | Căn như các tiêu đề khác **Không phải lỗi**: cột Ngày căn giữa cả tiêu đề lẫn dữ liệu như Giờ vào/ra; lưới trống nên nhìn tưởng lệch |
| D2/SE3 | Dải tab dưới tràn phải cuộn | Rút chữ tab hoặc co bề rộng tab **Sửa một phần**: `ThemedTabControl` tự nén lề chữ tab 14→10→6px; màn có trên 8 tab vẫn phải cuộn |
| SM4 | "Không có hóa đơn…" xuống 2 dòng | Một dòng, giữa khung **Đã sửa** (chữ ngắn một dòng) |
| QE1 | Báo giá: nút Xóa to đứng riêng; Số phiếu không có * | Đưa Xóa về hàng nút; thêm * **Đã sửa** |
| L2 | Tích điểm: tổng điểm ngoài vùng nhìn | Kiểm lại sau khi cột điểm Fill (nhóm 4), còn thiếu thì sửa **Đã sửa** (Chiến chọn 12/12): thu Địa chỉ 170→110, Email 150→100 và hiện cột Điểm tích lũy ngay sau Nhóm khách (`DisplayIndex`); thấy cả ở 1380px |
| P4 | Dòng chọn che số thứ tự | Kiểm lại sau màu chọn đầu dòng (nhóm 3), còn thiếu thì sửa **Đạt** sau màu chọn đầu dòng của nhóm 3 |
| TV1 | Thư viện ảnh: tiêu đề nhóm màu xanh hệ thống | Tự vẽ tiêu đề nhóm theo theme **Không sửa được đơn giản**: thử LVM_SETGROUPMETRICS nhưng Windows bỏ qua màu khi có visual style; phải tự vẽ cả danh sách ảnh |

## 3. Cần Chiến / sếp quyết (9)
| Mã | Câu hỏi |
|---|---|
| L4 | Màn đăng nhập: bỏ dòng chữ chạy ở đáy? |
| M6 | Màn chính: bỏ hoặc thu nhỏ băng rôn "QUẢN LÝ F&B CHUYÊN NGHIỆP" (chữ của theme mình đặt, không phải gốc)? |
| T4 | Nút đóng hộp: thống nhất "Đóng" hay "Thoát" (gốc dùng cả hai)? |
| T5 / C2 | Mũi tên ô chọn: thống nhất một kiểu cho mọi ô? |
| B4 / G3 | Chưa khai công ty thì báo cáo/mẫu in để trống thay vì "(TÊN CÔNG TY)", "(ĐỊA CHỈ)" (chữ mẫu có sẵn trong CSDL gốc)? |
| B3 | Cột "Tăng giảm so với tháng trước" (mẫu FastReport gốc) hiện biểu tượng lỗi: cần ảnh app gốc để so |
| — | Các quyết định cũ còn treo: tên sản phẩm, lối vào màn chính, ảnh nền đăng nhập, cỡ thẻ bàn, số nút chân màn bán hàng, ô mờ ở phiếu thu, cách làm nổi "Trả lại" và nút thanh toán chính, thẻ số liệu M4 ("—" khi admin chưa gắn cửa hàng) |
| — | FastReport: thanh công cụ xem trước tiếng Anh, dấu phân cách hàng nghìn là dấu phẩy |
| — | Viết tắt SM2 ở màn Quản lý bán hàng |

## 4. Chiến chốt (12/12/2026)
| Mã | Quyết định | Việc |
|---|---|---|
| L4 | Giữ dải chữ chạy màn đăng nhập | Không sửa |
| M6 | Giữ băng rôn màn chính | Không sửa |
| T4 | **Mọi hộp ghi "Đóng"** (thay 56 nút "Thoát") | Sửa |
| T5/C2 | Thống nhất một kiểu ô nhập (viền mảnh bo góc, focus cam, combo cùng viền/mũi tên) | Sửa, một đợt riêng |
| B4/G3 | Giữ "(TÊN CÔNG TY)", "(ĐỊA CHỈ)" như gốc | Không sửa |
| SM2 | "Đặt SL"; nút +/− to bằng nút cạnh | Sửa |
| FastReport | Chỉ đổi dấu ngăn nghìn sang dấu chấm; giữ thanh công cụ tiếng Anh | Sửa |
| M4 | Thẻ số liệu ghi "Chưa gắn cửa hàng" thay "—" | Sửa |
| | **Đã làm 12/12:** T4 đổi 102 chỗ "Thoát"→"Đóng" (nút hộp, CancelButtonText mẫu in, gợi ý "ESC: Đóng", menu "Đóng (Esc)"); giữ "Thoát" ở thoát hệ thống/thanh công cụ/cảm ứng/TV. SM2 "Đặt SL", +/− rộng 52 theo DPI, chữ to hơn (cả màn Sử dụng dịch vụ). FastReport: `ReportNumberCulture` bọc `Prepare()`. M4: cờ `HomeStats.NoStore`. | |
| | **T5/C2 đã làm 12/12:** mọi ô viền 1px bo góc 8, focus đổi màu chính (ô thường qua ThemedBorder Enter/Leave); InputBox/FieldFrame/DateBox bỏ viền dày 1,8/2,4px; ô chọn (ComboBox phẳng, combo trong FieldFrame, ImageCombo) cùng mũi tên chữ V `FieldArrow`. | |
| B3 | Còn treo: cần ảnh cột "Tăng giảm so với tháng trước" ở app gốc | Chờ ảnh |
| — | Quyết định của sếp (tên sản phẩm, lối vào màn chính, ảnh nền đăng nhập, cỡ thẻ bàn, số nút chân màn bán hàng, ô mờ phiếu thu, làm nổi "Trả lại"/nút thanh toán) | Để buổi gặp sếp |

## Đề xuất
Làm nhóm 2 (17 mục) thành một đợt; nhóm 3 cần Chiến trả lời trước.
