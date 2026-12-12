# Soát UI nhóm 5: báo cáo, danh sách phiếu, đầu kỳ (12/12/2026)

Base `2b681a6`. Chụp trên màn hình thật, 125%, 1920x1080, theme mặc định, CSDL dev. Ảnh: `docs/work/soat-ui/n5-*.png`.
Mức: A = thấy ngay, nên sửa trước; B = kém đẹp/không đồng nhất; C = nhỏ hoặc cần quyết.
Màn danh sách chụp trong cửa sổ xem trước ~1300-1420px; tab thật ở 1920 rộng ~1580px. Lỗi tràn chỉ ở khung hẹp ghi rõ "khung hẹp".

## Danh mục hóa đơn hủy (`n5-cancelledbill.png`)
| # | Mức | Lỗi |
|---|---|---|
| CB1 | A | **Đã sửa** ("Làm mới"; màn này không có phím F5 nên không ghi). Nút "Refresh" tiếng Anh, không ghi phím; các màn khác "Làm mới (F5)". |
| CB2 | B | **Đã sửa** (nền pha màu Primary của theme). Dải "Lưu ý: Bản hủy cũ…" nền xanh nhạt, không theo bảng màu theme. |
| CB3 | C | **Không sửa**: spec ghi để trống như gốc (mở màn tải toàn bộ). Từ/Đến để trống khi mở (các màn khác có ngày mặc định). Cần xem gốc. |

## Thống kê mặt hàng bán (`n5-itemsales.png`)
| # | Mức | Lỗi |
|---|---|---|
| IS1 | B | **Đã sửa** (nhãn + ô gộp một khối, xuống dòng cùng nhau). Nhãn "Lọc" đứng lẻ ở cuối hàng 1, không có ô; ô "Lọc tên hàng…" nằm đầu hàng 2. |
| IS2 | B | **Đã sửa** ("Tất cả cửa hàng", Id rỗng; sửa assert selftest). Ô "Cửa hàng" trống khi mở (như R3 Doanh thu đã sửa). |
| IS3 | C | Khối tổng: "Tổng tiền bán:" có ":", "Tổng tiền nhập" không; khối phải viết số trước, chú thích trong ngoặc sau ("0 (Tổng tiền lãi bán hàng)"). Có thể theo gốc. |

## Tồn kho ban đầu (`n5-openingstock.png`)
| # | Mức | Lỗi |
|---|---|---|
| OS1 | B | **Đã sửa** (cả màn Công nợ đầu kỳ dùng cùng nhãn). Nhãn có ":" ("Kho:", "Ngày:", "Tìm kiếm:", "Tổng giá trị:"). |
| OS2 | B | **Đã sửa** (chữ trái chỉ còn "x/y mặt hàng có tồn"). Chân màn: chữ trái "0/3 mặt hàng có tồn — Tổng giá trị" bị cụt (không có số), bên phải lại có "Tổng giá trị: [0]": lặp và thiếu. |

## Quản lý xuất kho, Báo giá bán hàng (`n5-stockexport.png`, `n5-quote.png`)
| # | Mức | Lỗi |
|---|---|---|
| SE1 | B | **Đã sửa** bằng `Controls/ToolbarFit.cs` dùng chung, gắn cho 8 màn danh sách (đặt hàng, nhập/xuất/chuyển kho, kiểm kê, báo giá, tạm ứng, thu chi, công nợ). Báo giá vừa ở 1300px; Xuất kho vừa từ ~1400px (nhãn tổng bên phải rộng). Thanh nút tràn, nút cuối bị cắt (khung hẹp; ở tab 1920 vừa sát). Cùng lỗi BK1 nhóm 4: nên áp cách co nút. |
| SE2 | B | **Đã sửa** trong `FilterTree.Arrange` (áp cả nhập kho, kiểm kê, thu chi). Xuất kho: tiêu đề "Kho hàng" nằm trên các ô lọc thay vì trên cây kho (như BK3). |
| SE3 | C | Dải tab dưới tràn, phải cuộn (như D2). |

## Lưu vết hoạt động (`n5-activitylog.png`)
| # | Mức | Lỗi |
|---|---|---|
| AL1 | B | **Đã sửa** (nút không chọn nền nhạt chữ thường). Hai nút chế độ "Tất cả thao tác" / "Theo hóa đơn" trông như nút lệnh; nút đang chọn chỉ đậm hơn chút, khó biết đang ở chế độ nào. |

## Chi tiết bán hàng theo mặt hàng (`n5-itemsalesdetail.png`)
| # | Mức | Lỗi |
|---|---|---|
| ID1 | C | Cột đầu cả hai lưới là "Ghi chú"; có cột "Bảo hành", "Mã sẵn có", "Bảo hành (dòng)" không dùng cho F&B. Có thể theo gốc. |

## Chi tiết hoạt động ngày (`n5-dailyactivity.png`)
Cùng lỗi báo cáo FastReport đã ghi ở nhóm 3 (B1, B2, B4): thanh công cụ tiếng Anh, dấu phẩy ngăn nghìn, "(TÊN CÔNG TY)". Nút "Tải dữ liệu (F5)" xuống hàng riêng (khung hẹp).

## Điều chỉnh hóa đơn, Công nợ nhà cung cấp (`n5-billadjust.png`, `n5-debtsupplier.png`)
Không có lỗi mới: Điều chỉnh hóa đơn dùng chung khung với Quản lý bán hàng (dòng hướng dẫn SM1 đã có); Công nợ NCC giống Công nợ khách (N1, N2 nhóm 3).

## Thấy thêm khi sửa
- Menu chuột phải ở hầu hết lưới/cây có mục "Refresh" tiếng Anh (khoảng 30 chỗ, `DetailGridMenu` và các `*Menus.cs`). Cần xem gốc có ghi vậy không trước khi đổi.

## Đề xuất
1. Sửa trước (A): CB1.
2. Tự sửa được (B): CB2, IS1, IS2, OS1, OS2, SE1 (cả Báo giá), SE2, AL1.
3. Cần quyết / xem gốc: CB3, IS3, ID1, SE3; nhóm báo cáo FastReport (gom chung với B1-B4).
