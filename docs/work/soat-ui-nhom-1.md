# Soát UI nhóm 1: đăng nhập, màn chính, danh mục mặt hàng (12/12/2026)

Base `f0fc630`. Chụp trên màn hình thật, 1920x1080, 125% (giống máy sếp) bằng `--render-*` với `KAZUKO_RENDER_ONSCREEN=1`.
Màn chính dựng bằng tài khoản thử nên thiếu menu: soát theo ảnh sếp gửi. Ảnh: `docs/work/soat-ui/`.
Mức: **A** = người dùng thấy ngay/khó dùng, **B** = xấu/thiếu đồng nhất, **C** = chi tiết. "Gốc?" = phải mở app gốc xem chữ/hành vi có từ gốc không.

## Chung (cả 3 màn)
| # | Mức | Lỗi |
|---|---|---|
| C1 | A | Tên sản phẩm không thống nhất: "KAZUKO F&B" (bộ cài), "KAZUKO FnB" (ảnh đăng nhập), "KAZUKO FNB" (tiêu đề cửa sổ), "PHẦN MỀM QUẢN LÝ KAZUKO FNB". Cần Chiến/sếp chốt một tên. |
| C2 | B | Ô nhập ba kiểu: ô tìm viền cam dày bo tròn, ô nhập viền mảnh bo góc, ô chọn danh mục viền khác. |
| C3 | B | Nút cam 3D cỡ chữ/độ cao khác nhau giữa các màn (thanh công cụ danh mục chữ nhỏ, chân hộp thoại chữ to). |

## Đăng nhập (`1-dang-nhap.png`)
| # | Mức | Lỗi |
|---|---|---|
| L1 | A | 6 ô "Quản lý đơn hàng", "Bán hàng điện thoại", "Quét mã order"... trong ảnh nền trông như nút bấm nhưng không bấm được; quảng cáo cả tính năng chưa có (bản điện thoại/tablet gác lại). |
| L2 | B | **Đã sửa** (tiêu đề "Chào mừng bạn" / "Thiết lập dữ liệu"). Chữ "Đăng nhập" lặp 3 lần trong một thẻ: tiêu đề, tab, nút. |
| L3 | B | **Đã sửa** (nút ngay dưới ô tích, dòng lỗi dưới nút, thẻ 528 → 504). Khoảng trống lớn giữa "Tự động đăng nhập" và nút ĐĂNG NHẬP; thẻ đăng nhập đè lên mép ảnh nền. |
| L4 | C | Dòng chữ chạy ở đáy lặp lại ý của ảnh nền, làm màn rối. |

## Màn chính (ảnh sếp)
| # | Mức | Lỗi |
|---|---|---|
| M1 | A | Một chức năng có tới 3 lối vào cùng lúc: dải menu (Hệ thống, Hoạt động...), dải nút to (Dịch vụ, Quản lý...), và các thẻ Truy cập nhanh. Màn rối, khó biết bắt đầu từ đâu. |
| M2 | A | AppFood, HĐĐT, Từ xa nằm ngay hàng đầu dù chưa cấu hình/chưa nối được; bán hàng (việc chính) không nổi bật hơn. |
| M3 | B | Dải menu vẽ thành từng hộp viền như nút, nặng mắt; biểu tượng nhiều kiểu màu khác nhau. |
| M4 | B | **Đúng spec, cần Chiến quyết**: Admin chưa gắn cửa hàng thì 3 ô theo cửa hàng hiện "—" (C8, chốt 08/12). CSDL mẫu của bộ cài luôn ở trạng thái này nên ai cài mới cũng thấy gạch. Đề xuất: hiện "Chưa gắn cửa hàng" thay cho "—". Thẻ số liệu: "Doanh thu hôm nay —", "Số đơn —" nhưng "Bàn 0 / 0", "Công nợ 0": chỗ gạch, chỗ số 0. |
| M5 | B | **Không sửa**: lưới thẻ cùng hàng cao bằng nhau là chủ ý; thẻ HĐĐT 2 cột theo cấu hình nhóm. Thẻ Truy cập nhanh cao bằng nhau nhưng số mục khác nhau (Khách hàng 2 mục, thừa trống); thẻ HĐĐT xếp 2 cột, thẻ khác 1 cột. |
| M6 | C | Băng rôn "QUẢN LÝ F&B CHUYÊN NGHIỆP" chiếm một dải cao, không có chức năng. |
| M7 | C | Nút "Tắt tất cả" (đóng mọi tab): nên là "Đóng tất cả". Gốc? |

## Danh mục mặt hàng (`3-danh-muc-mat-hang.png`, cửa sổ thử 1300px)
| # | Mức | Lỗi |
|---|---|---|
| D1 | A | **Đã sửa** (`CatalogView.Fit.cs`: nén ô tìm → lề chữ → khoảng cách). Thanh nút tràn mép phải khi cửa sổ hẹp ("In m..." bị cắt), không có chỗ xem nút bị che. |
| D2 | B | **Đã sửa** cột Loại mặt hàng (nới theo nội dung sau khi nạp). Cột "Loại mặt hàng" bị cắt chữ ("Mặt hàng kiêm vậ..."); lưới có thanh cuộn ngang dù còn chỗ. |
| D3 | B | Cây nhóm kiểu cũ (đường chấm, ô +/-), mục chọn chỉ tô nền dưới chữ. Hai nút + và bút chì không có chữ/gợi ý. |
| D4 | B | Tab dưới "Thông tin" chiếm 1/3 chiều cao chỉ để hiện 4 dòng ngày tạo/sửa. |
| D5 | C | Chữ nút lẫn tiếng Anh, viết thường: "Import định lượng", "Thêm excel", "Xuất excel". Gốc? |

## Hộp Mặt hàng
Đã sửa ở `f0fc630` (ảnh `4-hop-mat-hang-truoc.png` / `-sau.png`). Còn: ô chọn danh mục thấp hơn ô nhập (C2).

## Thấy thêm khi sửa
| # | Mức | Lỗi |
|---|---|---|
| L5 | C | Tab Cơ sở dữ liệu: nút "TẠO DATA", "CHỌN DATA" lẫn tiếng Anh. |
| C2 | B | **Đã sửa 12/12** ở b28bb09 (ô nhập một kiểu, xem docs/briefs/o-nhap-mot-kieu.md). |

## Đề xuất thứ tự sửa
1. Hỏi chốt: C1 (tên), M1-M2 (bỏ bớt lối vào nào, đưa gì lên đầu), L1 (ảnh nền) - đều là quyết định của sếp, nên đưa vào buổi gặp.
2. Tự sửa được ngay: D1, D2, M4, M5, L2, L3, C2.
3. Mở app gốc xem trước khi sửa: M7, D5, D3.
