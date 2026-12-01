# Brief: Menu Báo cáo B4 (kho)

- Spec: [`docs/specs/bao-cao/b4-kho.md`](../specs/bao-cao/b4-kho.md).
- **Đã push `ba384d3` lên main** (agy 1 vòng 940 s; Claude không sửa code). Push tay theo đúng các bước của `Publish-AgyFeature` vì Test-AgyBuild không đạt (xem dưới); Chiến cho push 02/12.
- Làm: 7 báo cáo kho vào khung `ReportSqlView`: TONKHO, XNT, XNT-CT, THEKHO, HSD-TON, HSD-HET, HSD-THEO. SQL nguyên văn gốc (chỉ thêm `CAST(@ToDate AS TIMESTAMP)` trong `DATEADD` tránh lỗi -804). Hậu xử lý XNT/THEKHO theo `code.cs` gốc, decimal. Quyền "Xem giá nhập": cột giá vốn về 0 và ẩn khỏi lưới/Excel/sao chép. Ô Mặt hàng THEKHO chỉ loại 0/2.
- Biên ngày: TONKHO/HSD-TON/HSD-HET truyền 0 giờ ngày chọn; XNT/THEKHO/HSD-THEO truyền 23:59:59 ngày cuối.
- Kiểm: build 0 lỗi; selftest mốc 1647/0 → 1653 đạt, 3 lỗi (B1-1, B3-1, B4-1: mở mục cây báo cáo). Ca B4 về in, Excel, decimal, không SQL trong View đều đạt.
- 3 ca lỗi nghi do Claude: selftest kẹt cả đêm ở hộp "Cảnh báo: Chưa có ca làm việc nào." + "THÊM BẢNG LƯƠNG" (ca PayrollUiTests, chập chờn, có từ trước); lệnh WM_CLOSE gỡ hộp gửi cả vào cửa sổ "KAZUKO FNB - Quản trị" nên báo cáo không mở được. **Chưa chạy lại để xác nhận** (Chiến bảo bỏ selftest).
- Còn: chạy lại selftest (hoặc riêng B1-1/B3-1/B4-1) khi rảnh; sửa ca Payroll UI để không bật hộp thoại chặn; bấm thử trên bản sao CSDL; so số với app gốc.
