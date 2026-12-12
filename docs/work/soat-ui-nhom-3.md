# Soát UI nhóm 3: kho, công nợ, quỹ, báo cáo, khách hàng (12/12/2026)

Base `ff98d61`. Chụp trên màn hình thật, 125%, 1920x1080, theme mặc định, CSDL dev (`--render-screen`, `KAZUKO_RENDER_ONSCREEN=1`). Ảnh: `docs/work/soat-ui/n3-*.png`.
Mức: A = thấy ngay, nên sửa trước; B = kém đẹp/không đồng nhất; C = nhỏ hoặc cần quyết.
Ghi chú chụp: màn danh sách chụp trong cửa sổ riêng nên tiêu đề và biểu tượng cửa sổ (biểu tượng WinForms, "DKHACHHANG") là của bản chụp, không tính lỗi.

## Phiếu kiểm kê kho (`n3-stocktakeedit.png`)
| # | Mức | Lỗi |
|---|---|---|
| K1 | A | **Đã sửa** (ô Tìm/ĐVT chia 60/40, khung trái 42%). Ô "Tìm (F3)" co về 0: chỉ còn một vạch dọc, không gõ được. Cùng lỗi E3 của phiếu nhập (cột Percent bị các cột cố định ăn hết). |
| K2 | C | Lưới trái chỉ có Mã hàng, Tên, ĐVT, ĐVT chẵn; không có tồn/giá nên khung trái rộng thừa. |

## Phiếu xuất kho, phiếu chuyển kho (`n3-stockexportedit.png`, `n3-stocktransferedit.png`, cùng `StockDocumentEditDialog`)
| # | Mức | Lỗi |
|---|---|---|
| K3 | A | **Đã sửa** (như phiếu nhập: 60/40, khung trái 46%). Ô "Tìm (F3)" chỉ khoảng 60px (lỗi E3 của phiếu nhập, chưa áp sang dialog này). |
| K4 | A | **Đã sửa** (hàng đệm cuối bảng đầu phiếu). Phiếu chuyển kho: khoảng trống lớn trên hàng "Diễn giải / Ghi chú" (lỗi E1 của phiếu nhập: hàng cuối nhận hết chiều cao thừa). Phiếu xuất cũng hở nhẹ trên "Ghi chú". |
| K5 | B | **Đã sửa** (3 hàng cao cố định 38 + hàng đệm). Phiếu xuất: khung "Tổng tiền" 3 hàng giãn đều cả khung, cách nhau rộng; khác phiếu nhập/chuyển (hàng sát nhau). |
| K6 | C | Phiếu xuất có ô "Nhà cung cấp" (xuất trả NCC?). Cần đối chiếu app gốc. |

## Tồn kho (`n3-inventory.png`)
| # | Mức | Lỗi |
|---|---|---|
| K7 | B | **Không sửa**: tổng nằm ở cột Giá trị vốn/Giá trị bán bên phải (phải cuộn ngang); cộng số lượng các ĐVT khác nhau không có nghĩa. Hàng "Tổng cộng" không có số ở cột Tồn kho (chỉ có chữ). |
| K8 | B | **Đã sửa** (`ThemeApplier`: màu chọn ô đầu hàng theo theme, áp mọi lưới). Ô đầu hàng đang chọn màu xanh hệ thống (không theo theme), cạnh hàng chọn màu cam. |
| K9 | C | Cột "Tồn 2 ĐVT" trống với mọi mặt hàng, chiếm bề ngang. |

## Công nợ khách hàng (`n3-debtcustomer.png`)
| # | Mức | Lỗi |
|---|---|---|
| N1 | C | Lưới trên tràn ngang (cột "Còn nợ" bị cắt) dù khung còn rộng; cột Tên/Địa chỉ rộng thừa. |
| N2 | C | Tab "Hóa đơn" có viền cam đôi quanh lưới (lưới có viền riêng trong tab có viền). |

## Tồn quỹ (`n3-fund.png`)
| # | Mức | Lỗi |
|---|---|---|
| Q1 | A | **Đã sửa** (bỏ FullRowSelect của cây quỹ). Cây quỹ: nút "Tất cả" đang chọn có hai màu chồng nhau (xanh hệ thống cả hàng, cam chỉ ở chữ). Cây ở Tồn kho, Công nợ chọn đúng màu cam. |
| Q2 | B | **Không sửa**: bản chụp rộng 1300px; tab thật ở 1920 rộng khoảng 1580px nên đủ cột. Chỉ cắt khi màn hình hẹp (laptop 1366). Lưới có cột Thu ở mép phải bị cắt; chi/tồn phải cuộn ngang mới thấy. Cột "Tài khoản" rộng mà trống. |
| Q3 | B | **Không sửa**, cùng lý do Q2. Nút "Làm mới (F5)" xuống hàng riêng, để trống cả một dải ngang. |
| Q4 | C | 4 ô số liệu không có viền/nền phân biệt rõ với nền; dòng cảnh báo "Chưa nhập số dư đầu kỳ" chữ xám nhỏ, dễ bỏ qua. |

## Thống kê doanh thu (`n3-revenue.png`)
| # | Mức | Lỗi |
|---|---|---|
| R1 | A | **Đã sửa** (cả `RevenueReportView`, `ItemSalesView`). Nút "Refresh (F5)" tiếng Anh; các màn khác "Làm mới (F5)". Cùng lỗi ở Thống kê mặt hàng bán (`ItemSalesView`). |
| R2 | B | **Đã sửa** (`FormatDiscount`: 0 thì không dấu trừ; sửa luôn assert selftest). Giảm giá hiện "-0". |
| R3 | B | **Đã sửa** (mục đầu ghi "Tất cả cửa hàng", Id vẫn rỗng; sửa assert selftest). Ô "Cửa hàng" trống khi mở; các màn khác mặc định "Tất cả cửa hàng" hoặc cửa hàng của máy. |
| R4 | B | Nhãn khối tổng hợp viết HOA xám toàn bộ (TIỀN HÀNG, GIẢM GIÁ…), khó đọc; dòng "TỔNG THỰC THU (TIỀN MẶT + THẺ + …)" dài. |
| R5 | C | Tiêu đề cột "Ngày" căn phải, các tiêu đề khác căn trái. |

## Tổng hợp kết quả kinh doanh (`n3-businessresult.png`)
| # | Mức | Lỗi |
|---|---|---|
| B1 | B | Thanh công cụ xem báo cáo FastReport tiếng Anh, biểu tượng nhỏ (Print, Save, Close). |
| B2 | B | Số dùng dấu phẩy ngăn nghìn ("527,000"), khác cả app ("527.000"). |
| B3 | C | Cột "Tăng giảm so với tháng trước" có biểu tượng mũi tên/ảnh lỗi. Mẫu có thể lấy từ app gốc: đối chiếu trước khi sửa. |
| B4 | C | Đầu báo cáo "(TÊN CÔNG TY)", "(ĐỊA CHỈ)": CSDL dev chưa khai thông tin công ty; nếu chưa khai thì nên để trống thay vì chữ giữ chỗ. |

## Danh mục khách hàng (`n3-cat-DKHACHHANG.png`)
| # | Mức | Lỗi |
|---|---|---|
| D1 | B | Hai nút trên cây nhóm (+, bút) không có chữ; nút bút mờ không rõ đang tắt hay bật. |
| D2 | C | Dải tab dưới tràn, phải dùng mũi tên cuộn (Phiếu thu, Phiếu chi, Phi…). |
| D3 | C | **Đã sửa** (bỏ ":" ở tab Thông tin của danh mục và 7 màn danh sách phiếu). Tab "Thông tin": nhãn có dấu hai chấm, khác các hộp đã sửa. |

## Đề xuất
1. Sửa trước (A, tự sửa được): K1, K3, K4 (áp cách sửa E1/E3 sang kiểm kê, xuất, chuyển kho), Q1, R1.
2. Tiếp theo (B, tự sửa được): K5, K7, K8, R2, R3, Q2, Q3, D3.
3. Cần quyết hoặc xem app gốc: K6, B1–B4, R4, N1, D1, D2.
