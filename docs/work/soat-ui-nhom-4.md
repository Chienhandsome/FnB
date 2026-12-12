# Soát UI nhóm 4: hệ thống, đặt hàng, báo giá, tích điểm, khuyến mại, quản lý bán hàng (12/12/2026)

Base `b8bf873`. Chụp trên màn hình thật, 125%, 1920x1080, theme mặc định, CSDL dev. Ảnh: `docs/work/soat-ui/n4-*.png`.
Mức: A = thấy ngay, nên sửa trước; B = kém đẹp/không đồng nhất; C = nhỏ hoặc cần quyết.
Màn danh sách chụp trong cửa sổ xem trước 1300px (tab thật ở 1920 rộng hơn ~1580px): lỗi tràn ngang chỉ ghi khi vẫn xảy ra ở bề rộng thật.

## Khách đặt hàng (`n4-booking.png`)
| # | Mức | Lỗi |
|---|---|---|
| BK1 | A | **Đã sửa** (`BookingListView.Fit.cs`: nén lề chữ rồi khoảng cách nút cho vừa một hàng). Thanh nút tràn: sau "Tổng" còn một nút bị cắt chỉ thấy chữ "P". 9 nút + nhãn đếm cần ~1250px nên ở tab thật vẫn sát mép. Cách co nút của danh mục (`CatalogView.Fit.cs`) chưa áp sang màn này. |
| BK2 | B | **Đã sửa** phần chọn (`HideSelection = false`); biểu tượng giữ nguyên. Cây "Phương thức đặt": không thấy nút nào đang chọn (Tất cả không tô màu); biểu tượng mỗi nút một kiểu (quả cầu, sao, kim cương tím). |
| BK3 | B | **Đã sửa** (tiêu đề xuống ngay trên cây). Tiêu đề "Phương thức đặt" nằm trên các ô lọc Số phiếu/Từ ngày… thay vì ngay trên cây nó đặt tên. |

## Quản lý bán hàng (`n4-salesmanage.png`)
| # | Mức | Lỗi |
|---|---|---|
| SM1 | A | **Đã sửa** (`SalesManageView.NoBill.cs`: phủ cả khung bằng dòng hướng dẫn, không đổi Enabled/Visible bên dưới). Chưa chọn hóa đơn thì cả khung phải (ô, nút, nhãn) tô nền cam nhạt + chữ xám: trông như hỏng. Nên có thông báo "Chọn một hóa đơn bên trái" hoặc làm ô rỗng nhạt hơn. |
| SM2 | B | Tiêu đề cột viết tắt: "Đ giá", "T tiền", "SL", nút "Đặt sl". Nút "+", "−" rất nhỏ cho cảm ứng. |
| SM3 | B | **Không sửa**: khung trái = 36% bề ngang, ở tab thật 1920 rộng ~680px (bản chụp 1380px). Tên hàng ở cột chọn món (250px cố định) vẫn có thể bị cắt. Lưới trái hẹp (430px): cột "Khách h…" bị cắt; tên hàng bên phải "Tra sua tra…" bị cắt. |
| SM4 | C | Dòng báo trống "Không có hóa đơn…" xuống 2 dòng dưới đáy lưới. |

## Cấu hình toàn hệ thống (`n4-admin-config.png`)
| # | Mức | Lỗi |
|---|---|---|
| G1 | B | **Đã sửa** (bỏ ":" cuối nhãn khi hiển thị, không sửa CSDL). Nhãn lẫn lộn: "Tên công ty:", "Địa chỉ:", "Logo:", "Số điện thoại:", "Email:" có dấu hai chấm; "Lời cảm ơn", "Fax" không. |
| G2 | B | **Đã sửa** (cột nhãn mỗi trang vừa nhãn dài nhất, trong khoảng 28%-50%). Cột nhãn quá rộng (ô bắt đầu ở giữa khung, cách nhãn ~250px); ô không kéo tới mép phải. |
| G3 | C | Giá trị mẫu "(TÊN CÔNG TY)", "(ĐỊA CHỈ)" là dữ liệu gốc trong CSDL; nên coi là trống (gợi ý mờ) thay vì chữ thật. Liên quan B4 nhóm 3. |

## Quản lý người sử dụng (`n4-admin-users.png`)
| # | Mức | Lỗi |
|---|---|---|
| U1 | B | Hộp rất to (gần kín màn hình) mà khung phải chỉ có một dòng chữ HOA "MỜI BẠN CHỌN…" ở góc. |
| U2 | C | Biểu tượng nhóm mỗi nhóm một kiểu (sao, danh sách, vé, người). Cần xem lấy từ đâu (gốc hay mã). |

## Đổi mật khẩu, Sao lưu CSDL (`n4-sys-password.png`, `n4-sys-db-backup.png`)
| # | Mức | Lỗi |
|---|---|---|
| P1 | B | **Đã sửa** Đổi mật khẩu (lề trái 16px). Đổi mật khẩu: lề trái nội dung ~12px (chữ gần dính viền), Sao lưu ~30px, các hộp khác ~24px. |
| P2 | B | **Đã sửa** (Đổi mật khẩu, Sao lưu). Nhãn có dấu hai chấm ("Mật khẩu cũ:", "Sao lưu tới:"), khác các hộp đã sửa. |

## Khách hàng thân thiết (`n4-loyalty.png`)
| # | Mức | Lỗi |
|---|---|---|
| L1 | B | **Đã sửa** phần trống (cột Số phiếu giãn); thứ tự cột giữ theo spec (như gốc). Lưới hóa đơn dưới không giãn hết bề ngang (trống bên phải); cột "Điểm" đứng trước "Số phiếu". |
| L2 | C | Hàng "Tổng cộng" lưới trên không thấy tổng điểm (cột điểm nằm ngoài vùng nhìn). |

## Báo giá (`n4-quoteedit.png`)
| # | Mức | Lỗi |
|---|---|---|
| QE1 | C | Nút "Xóa" to đứng riêng góc phải trên (đang mờ khi thêm mới); "Số phiếu" không có dấu * như các phiếu khác. |

## Giao diện chương trình, Đợt khuyến mại (`n4-admin-themes.png`, `n4-promotionedit.png`)
Không thấy lỗi đáng kể. Giao diện: dải trống ~70px dưới các thẻ.

## Đề xuất
1. Sửa trước (A, tự sửa được): BK1, SM1 (cần chốt cách hiển thị: chữ hướng dẫn hay làm nhạt).
2. Tiếp theo (B, tự sửa được): BK2, BK3, SM3, G1, G2, P1, P2, L1.
3. Cần quyết hoặc xem app gốc: SM2 (tên cột viết tắt có từ gốc?), G3, U1, U2, L2, QE1.
