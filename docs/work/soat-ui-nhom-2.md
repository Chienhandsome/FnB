# Soát UI nhóm 2: bán hàng, nhập kho, phiếu thu (12/12/2026)

Base `46590b2`. Chụp trên màn hình thật, 125%, bằng `--render-screen preview.*` (`KAZUKO_RENDER_ONSCREEN=1`), CSDL bản sao dev.
Ảnh: `docs/work/soat-ui/n2-*.png`. Khung chụp: Sử dụng dịch vụ 1360x760, các màn khác theo cỡ mặc định.
Mức: **A** = thấy ngay/khó dùng, **B** = xấu/thiếu đồng nhất, **C** = chi tiết. "Gốc?" = mở app gốc xem trước khi sửa.
Phiếu chi cùng khuôn phiếu thu. Hộp Thanh toán soát sau bằng `preview.payment` (bill mẫu 125.000đ, cấu hình CSDL dev: có Thẻ ATM, chưa bật chuyển khoản/voucher/điểm).

## Sử dụng dịch vụ (`n2-service.png`)
| # | Mức | Lỗi |
|---|---|---|
| S1 | A | **Đã sửa** (2 ô đầu phiếu co giãn theo bề ngang). Nút "Bắt đầu" đè lên nhãn ô bên cạnh (chỉ còn thấy chữ "y" của "Giờ ra"). |
| S2 | A | Thẻ bàn rất to (~180x140): khung 760px chỉ thấy 4 bàn, quán 20-30 bàn phải cuộn nhiều. Dải tab tầng bị cắt ("t...") phải bấm mũi tên. |
| S3 | B | **Không phải lỗi code**: ảnh nhóm do người dùng gán (`DNHOMMATHANG`), đây là dữ liệu thử. Biểu tượng nhóm hàng sai nghĩa: "Đồ ăn" mang biểu tượng VIP, "Tra sua" biểu tượng người (lấy nhầm bộ biểu tượng khách hàng). |
| S4 | B | Nút "<< Thêm" / "Giảm >>": mũi tên khó hiểu hướng; cột nút giữa có khoảng trống lớn giữa "Xóa" và "% theo nhóm". |
| S5 | B | Tab dọc "TỔNG / GHI CHÚ" chữ xoay 90°, khó đọc. |
| S6 | B | Ô chỉ đọc (Số khách, Khách hàng, Giảm giá) tô hồng đậm, trông như ô lỗi hoặc ô quan trọng. |
| S7 | C | Chú thích màu trạng thái bàn xuống 3 dòng, "Trống" lẻ một mình. |
| S8 | C | Tiêu đề cột viết tắt "Đ giá", "T tiền". Gốc? |

## Quản lý nhập kho (`n2-purchase.png`)
| # | Mức | Lỗi |
|---|---|---|
| P1 | B | Cột đầu lưới là "Ghi chú" (thường trống), "Số phiếu" đứng thứ hai. Gốc? |
| P2 | B | Tab dưới có 7+ tab tràn phải mũi tên, gồm cả tab không liên quan phiếu nhập ("Đơn hàng chi tiết giờ", "In chế biến"). Gốc? |
| P3 | C | Lọc kho hai lần: ô "Kho nhập" và cây kho ngay bên dưới. |
| P4 | C | Dòng đang chọn che số thứ tự (chữ "1" mờ trên nền cam). |

## Phiếu nhập kho (`n2-purchaseedit.png`)
| # | Mức | Lỗi |
|---|---|---|
| E1 | A | **Đã sửa** (thêm hàng đệm cuối bảng). Khoảng trống lớn giữa hàng "Nhân viên nhập" và "Ghi chú" ở phần đầu phiếu. |
| E2 | B | Hai lưới đều có thanh cuộn ngang; lưới trái cắt cột "ĐV...", lưới phải không thấy cột Thành tiền. |
| E3 | B | **Đã sửa** (ô tìm/ĐVT chia 60/40, khung trái 46%). Ô "Tìm (F3)" chỉ rộng ~60px, nhỏ hơn cả ô SL. |
| E4 | B | 6 nút chân trang (Lưu & In, Lưu & Xem in, Lưu, Lưu & Mới, Lưu & thoát, Thoát), 5 nút nhạt như bị tắt. |
| E5 | C | Thanh tiêu đề có nút thu nhỏ/phóng to, hộp Mặt hàng và Phiếu thu thì không. |

## Phiếu thu (`n2-phieuthu.png`)
| # | Mức | Lỗi |
|---|---|---|
| T1 | B | **Đã sửa 12/12** (`PhieuThuDialog.ObjectTypeRow.cs`: "Loại đối tượng" thành hàng riêng trên "Tên đối tượng", nhãn bên trái, thu bề rộng layout cho ô giãn kín hộp). Trước đó: "Loại đối tượng" nhãn nằm trên ô và ô thò ra ngoài mép phải các ô khác; mọi ô khác nhãn bên trái. |
| T2 | B | Ba ô Nhân viên / Khách hàng / Nhà cung cấp cùng hiện mờ; chỉ một ô dùng theo Loại đối tượng. |
| T3 | C | **Đã sửa** nhãn lệch và dấu hai chấm (`DynamicForm`, chỉ phiếu thu/chi dùng); khoảng cách dòng giữ theo layout gốc. Nhãn lệch: "Nhà cung cấp" thụt hơn các nhãn khác; "Số tiền: *" có dấu hai chấm, nhãn khác không. Khoảng cách dòng không đều (trước "Tên đối tượng" rộng hơn). |
| T4 | C | Nút đóng ghi "Đóng", các hộp khác ghi "Thoát". |
| T5 | C | Mũi tên ô chọn kiểu khác hộp Mặt hàng/Phiếu nhập (thuộc C2 nhóm 1). |

## Hộp Thanh toán (`n2-payment.png`)
| # | Mức | Lỗi |
|---|---|---|
| H1 | A | **Đã sửa**: `NumberBox` có lề chữ 4px mỗi bên (EM_SETMARGINS, áp mọi ô số); nhãn "Phải thanh toán" chữ thường, đậm. Số "PHẢI THANH TOÁN" chạm sát mép phải ô (không có lề), chữ đậm to hơn ô; nhãn viết HOA một mình. |
| H2 | A | "Trả lại" (số thu ngân cần nhìn nhất) cùng cỡ, cùng kiểu với các ô khác; không nổi bật. |
| H3 | B | **Không sửa, đúng spec nhập số**: ô đang có con trỏ thì bỏ dấu nghìn để gõ; hộp mở ra con trỏ đặt sẵn ở ô này nên lúc nào cũng thấy. "Khách đưa" hiện "125000" không có dấu chấm nghìn, các ô khác "125.000". |
| H4 | B | **Đã sửa** (`TableCaption`: tên đã có "Bàn"/"Ban" thì không thêm). Tiêu đề phụ "Bàn Ban 2": lặp chữ khi tên bàn đã có "Bàn"/"Ban" (`BuildSubtitle` luôn thêm "Bàn "). |
| H5 | B | **Đã sửa** (`AddRow` bỏ ":" cuối nhãn). Nhãn có dấu hai chấm ("Khách hàng:", "Nợ cũ:"), khác các hộp khác đã bỏ. |
| H6 | B | 4 nút chân cùng kiểu, không có nút chính nổi bật; "Thanh toán & In" không ghi phím tắt, hai nút kia có (F9, F8). |
| H7 | C | Ô "Tài khoản" hiện dù chưa có tài khoản ngân hàng nào (rỗng). Theo spec §3.7, ghi lại để Chiến xem. |
| H8 | C | Khoảng trống dưới "Trả lại" trước hàng nút. |

## Đề xuất
1. Sửa trước (A, tự sửa được): S1, E1, rồi S3, E3, T1-T3. Hộp Thanh toán: H1, H3, H4, H5 tự sửa được; H2, H6 nên hỏi cách làm nổi bật.
2. Cần sếp/Chiến quyết: S2 (cỡ thẻ bàn, có cho chọn cỡ không), E4 (giữ bao nhiêu nút), T2 (ẩn hay mờ ô không dùng).
3. Mở app gốc trước: S8, P1, P2.
