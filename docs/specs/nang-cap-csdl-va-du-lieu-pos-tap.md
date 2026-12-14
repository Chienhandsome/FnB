# Spec: Nâng cấp cột cho CSDL chính + dùng dữ liệu POS TAP cũ

- Trạng thái: **CHỜ CHIẾN DUYỆT**. Chiến chốt 14/12/2026. Base `b227e5a`.
- Loại: **nặng** (đổi cấu trúc `DATA.FDB` lần đầu). Làm **trước** `mst-nha-cung-cap.md`, `quet-cccd-nhan-vien.md`, `tra-no-ncc-theo-phieu.md` (cần cột mới).
- Thay quy ước "không đổi cấu trúc DATA.FDB" trong `CLAUDE.md`/`kazuko-tea-clone.md` **chỉ cho các cột liệt kê ở §2** (Chiến chốt 14/12: MST, CCCD và liên kết phiếu xuất trả → phiếu nhập thêm cột vào DATA.FDB). Sửa `CLAUDE.md` phải trình diff cho Chiến trước.

## 1. Dùng dữ liệu POS TAP cũ (mục 20 feedback)
- Dữ liệu cũ = file `DATA.FDB` của app gốc POS TAP (cùng schema). Không phải nhập từ phần mềm đời trước (`nhap-du-lieu-he-cu.md` vẫn gác).
- Hộp đăng nhập đã chọn được đường dẫn CSDL (`LoginForm`, `settings.DatabasePath`). Cần làm:
  1. **Kiểm**: mở **bản chép** `POS TAP/Database/DATA.FDB` và `Kazuko_FnB/Database/DEMO.FDB` (bản có dữ liệu) bằng app mới; bấm các màn chính (bán hàng mở bàn/gọi món/thanh toán trên bản chép, danh mục, kho, báo cáo vài cái). Ghi màn nào lỗi vào brief; sửa chỗ vỡ do dữ liệu gốc (NULL, mã lạ...).
  2. **Chức năng**: nếu chọn file CSDL chưa từng mở bằng app mới thì trước khi nâng cấp cột (§2): hỏi "CSDL này sẽ được nâng cấp để dùng với phần mềm mới. Sao lưu trước?" Có → chạy sao lưu sẵn có (`BackupDatabaseDialog`/`AutoBackupService`) rồi nâng cấp. Không → vẫn nâng cấp (cột thêm vào đều cho phép rỗng).
- **Không** bao giờ mở/sửa `POS TAP/Database/DATA.FDB` gốc trong repo; kiểm trên bản chép.

## 2. Nâng cấp cột khi mở CSDL
- Lớp mới trong `Kazuko_FnB.Data` (vd `MainDbUpgrade.cs`, ≤ 500 dòng), chạy một lần mỗi phiên ngay sau khi đăng nhập kết nối CSDL thành công, trước khi mở MainForm.
- Mỗi cột: kiểm `RDB$RELATION_FIELDS`, chưa có thì `ALTER TABLE ... ADD ...` (cho phép NULL, không default). Idempotent; không cần khóa phiên bản. Mẫu viết như `KitchenStationStore` (DDL riêng một giao dịch, commit trước khi dùng).
| Bảng | Cột | Kiểu | Dùng cho |
|---|---|---|---|
| `DNHACUNGCAP` | `MASOTHUE` | `VARCHAR(20) CHARACTER SET UTF8` | `mst-nha-cung-cap.md` |
| `DNHANVIEN` | `SOCCCD` | `VARCHAR(20) CHARACTER SET UTF8` | `quet-cccd-nhan-vien.md` |
| `DNHANVIEN` | `NGAYSINH` | `DATE` | như trên |
| `DNHANVIEN` | `GIOITINH` | `SMALLINT` (1 nam, 0 nữ, NULL chưa rõ) | như trên |
| `DNHANVIEN` | `NGAYCAPCCCD` | `DATE` | như trên |
| `TDONHANG` | `TDONHANGGOCID` | `VARCHAR` cùng kiểu/charset với `TDONHANG.ID` | `tra-no-ncc-theo-phieu.md` §2b (phiếu xuất trả → phiếu nhập gốc) |
- Kiểu charset theo cột chữ sẵn có của bảng (kiểm `RDB$FIELDS` cột `NAME` cùng bảng, dùng đúng charset/collation đó).
- Người dùng Firebird không có quyền ALTER (chế độ máy chủ): báo một câu, app vẫn chạy, ô MST/CCCD ẩn (đọc cờ "có cột" từ lớp nâng cấp).
- `TEMPLATE.FDB` của bộ cài và "Tạo CSDL mới": đi qua cùng đường nâng cấp khi mở lần đầu; không sửa file template bằng tay.

## 3. App gốc sau khi nâng cấp
- Phải kiểm: mở bản chép đã nâng cấp bằng **app gốc POS TAP** (bản chép ngoài repo, xem memory "Vướng thì mở app gốc"), mở danh mục nhân viên, NCC, bán một bill. Ghi kết quả. Nếu app gốc lỗi vì cột lạ thì **dừng, báo Chiến** (không tự đổi hướng).

## 4. Nghiệm thu
- [ ] Mở bản chép DATA.FDB gốc lần đầu: hỏi sao lưu, nâng cấp xong 6 cột có trong `RDB$RELATION_FIELDS`; mở lần hai không hỏi, không ALTER lại.
- [ ] DEMO.FDB: các màn chính mở được, danh sách lỗi (nếu có) ghi trong brief.
- [ ] App gốc mở được bản đã nâng cấp (hoặc đã dừng báo Chiến).
- [ ] Không commit file `.fdb` nào.
