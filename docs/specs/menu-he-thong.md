# Spec: Menu "Hệ thống" và bỏ "Công cụ nhà phát triển"

- Trạng thái: **ĐÃ DUYỆT** (Chiến trả lời Q1–Q8 ngày 29–30/11/2026 qua phiên điều phối: "q1, q3: giữ đề xuất. q2: vẫn chạy. q4: như gốc. q8: có"; Q5, Q7 trả lời trước đó). Không còn câu hỏi mở. Loại: **nặng** (`workflow-agy.md` §10.1). Chưa code.
- Base: `origin/main` @ `72517a9` (đã `git fetch origin main`).
- Nguồn Chiến: ghi chú 29/11 ("bỏ Công cụ nhà phát triển"; "mấy chức năng ở menu Hệ thống chưa làm xong", chưa nói mục nào). Spec nền: `he-thong.md` §4.6, §4.7, §8b, quyết định 19/11. Phiên khác đang sửa nhóm "Số phiếu" của Cấu hình toàn hệ thống: spec này **không đụng** màn đó.
- Phần chưa kiểm được ghi rõ ở §6.

## 1. Mục tiêu

1. Bỏ hẳn mục "Công cụ nhà phát triển" (Quản trị).
2. Menu Hệ thống chạy đủ như app gốc: Cơ sở dữ liệu… (Tạo mới / Sao lưu / Phục hồi), Đổi mật khẩu đăng nhập, Đăng xuất (Ctrl+Shift+L), Thoát (Ctrl+Q). Không đổi cấu trúc CSDL.

## 2. Bỏ "Công cụ nhà phát triển": việc cần làm

Hiện chỉ có **một mục menu trống**, chưa có màn nào:

| # | Chỗ | Bằng chứng | Việc |
|---|---|---|---|
| 1 | Dòng thêm mục menu | `Kazuko_FnB.UI/Shell/MainMenuBuilder.cs:225` (`Item("admin.devtools", …)`) | Xóa dòng. |
| 2 | Icon | `Kazuko_FnB.UI/Shell/IconCatalog.cs:45` (`P("công cụ nhà phát triển", "command_line")`) | Xóa cặp ánh xạ (vô hại nếu để, nhưng dọn cho sạch). |
| 3 | Bảng tra màn | `ScreenFactory.cs:20-64`: **không có** `admin.devtools` | Không phải sửa. Mục này lâu nay mở tab tạm "sẽ được bổ sung". |
| 4 | Quyền | `SFUNCTION` (bản chép `POS TAP/Database/DATA.fdb`): truy vấn `NAME CONTAINING 'phát triển'` ra **0 dòng**; `SecurityModels.cs:42-48`: chức năng không có dòng quyền thì chỉ Admin thấy. | Không có dòng quyền/`SGROUPROLE` nào cần xóa. |
| 5 | `SMENU` | Truy vấn tên chứa "phát triển" ra 0 dòng (chỉ "Danh mục mật khẩu wifi" và "Nhập dữ liệu từ hệ thống cũ" khớp các từ khác). | Không có dòng DB nào để lược. |
| 6 | Tài liệu | `he-thong.md:36`, `he-thong.md:213`, `kazuko-tea-clone.md:22` đều xếp "Công cụ nhà phát triển" vào danh sách "làm sau" | Sửa thành "đã bỏ (Chiến 29/11)". |
| 7 | Selftest | Tìm `devtools`/"nhà phát triển" trong `*.cs`: chỉ ra 3 dòng ở trên, không ca selftest nào | Không phải sửa. Nên thêm 1 ca: menu Quản trị của Admin **không** có mục này. |

**Không được xóa nhầm:** "mật khẩu nhà phát triển" khóa tab **Mẫu hóa đơn** trong Cấu hình toàn hệ thống (`docs/specs/in-dot-2.md:12`, `ConfigRepository.cs:60`). Đó là chức năng khác (cổng mở Designer). Xem Q1.

Sửa code ước tính: 2 dòng + 1 ca selftest + 3 dòng docs. Một patch nhỏ.

## 3. Hiện trạng từng mục menu Hệ thống

Menu dựng cứng trong mã `MainMenuBuilder.cs:310-345` (`BuildSystemMenu`); app gốc **không** có mục nào của nhóm này trong `SMENU` (truy vấn tên chứa "Hệ thống/Thoát/Đăng xuất/mật khẩu" ra đúng 2 dòng không liên quan) nên menu do engine `No1Lib.Core` dựng. Mã `SharedCode` (`SCONFIG`, blob `81:1492`) hàm `No1System_OnCustomSeeMenu` (dòng 1005-1042 của bản dump) **không lọc** mục nào của Hệ thống (chỉ lọc Chấm công, Dịch vụ MTB, Bảng giá, Thông báo sửa chữa, Loại phòng, Máy in theo khu vực). Menu app gốc xem ảnh `docs/specs/img/he-thong/menu-he-thong-csdl.png`.

| Mục | App gốc | Bản viết lại | Kết luận |
|---|---|---|---|
| **Cơ sở dữ liệu… ▸ Tạo mới / Sao lưu / Phục hồi** | Ba mục con (ảnh). Tạo mới: mở hộp lưu file `*.fdb`. Sao lưu: hộp có ô "Sao lưu tới" + Thực hiện/Đóng, dòng đỏ "chỉ sao lưu khi ứng dụng chạy trên máy chủ". Phục hồi: hai ô File sao lưu (`*.gbk`) và File khôi phục, Thực hiện/Đóng (`he-thong.md` §8b) | Menu có, **cả 3 mở tab tạm** "sẽ được bổ sung": `MainMenuBuilder.cs:317-319`, không có dòng nào trong `ScreenFactory.cs`. Quyền gắn đúng 3 chức năng `SFUNCTION` nhóm "Cơ sở dữ liệu" (truy vấn xác nhận 3 dòng). | **CHƯA LÀM.** Đây là mục trống chắc chắn nhất. |
| **Đổi mật khẩu đăng nhập** | Hộp 3 ô + Ghi dữ liệu/Thoát; trống thì hỏi xác nhận (ảnh `doi-mat-khau*.png`) | Đã có: `ScreenFactory.cs:28` → `ChangePasswordDialog.cs`; luật ở `PasswordPolicy.cs` (cũ sai, nhập lại lệch, trùng cũ, trống hỏi xác nhận) đúng quyết định 19/11; có selftest `SelfTest.cs:1955-1973`. | **Xong.** Chưa kiểm lại bằng cách bấm thật (§6). |
| **Đăng xuất khỏi hệ thống (Ctrl+Shift+L)** | Có, phím tắt như ảnh | `MainMenuBuilder.cs:324-325` gắn Ctrl+Shift+L; `MainForm.cs:271-278` hỏi "Bạn có muốn đăng xuất khỏi hệ thống không?" rồi quay lại đăng nhập (`Program.cs:61-62`). | **Chạy, nhưng khác chữ và nút mặc định so với app gốc** (đã bấm thử 29/11, xem §3a, Q4). |
| **Thoát khỏi hệ thống** | Ảnh ghi **Ctrl+Q** ở cuối dòng; hỏi "Bạn có muốn thoát khỏi hệ thống không?" (`danh-muc-mat-hang.md:223`) | `MainMenuBuilder.cs:326` **không gán phím tắt**; tìm `Ctrl+Q`/`Keys.Q` trong `*.cs` không ra gì. Hỏi xác nhận đúng chữ (`MainForm.cs:280-286`, `296-308` cho nút ✕). | **Thiếu Ctrl+Q**, nhưng trùng với "Quản lý bán hàng" (Q5). |
| Dòng kẻ giữa "Đổi mật khẩu" và "Đăng xuất" | Có (ảnh) | `MainMenuBuilder.cs:332` có | Khớp. |

Ghi chú nền cho mục Cơ sở dữ liệu (bằng chứng từ app gốc):

- Sao lưu dùng **Firebird backup, file `.gbk`**: `SFORM/Nhập dữ liệu__2460ed2f/code.cs:164-193` (`FbBackup`, `FbBackupFlags.IgnoreLimbo`, thư mục `<thư mục app>\Data\Backup\`, tên `bak_MM_dd_yyyy_HH_mm_tt.gbk`, thêm `_1`, `_2`… nếu trùng).
- Sao lưu **tự động** cũng có: thư mục `POS TAP/Data/Backup` có 30 file `bak_MM_dd_yyyy.gbk` (mỗi ngày một file, mới nhất `bak_11_29_2026.gbk` 21:27 hôm nay); cấu hình `SCONFIG`: `TuDongSaoLuuDuLieu` = 30 (bật), `SoNgaySaoLuu` = 1, `SoFileSaoLuu` = 10, `DuongDanSaoLuu` = 0 (không đặt đường dẫn). 30 file > 10 nên **luật xóa bớt file cũ chưa rõ** (mã nằm trong `No1Lib`, chưa đọc).
- Bản viết lại đã có sẵn việc chép `Data\TEMPLATE.FDB` ra file mới: `DatabaseService.CreateFromTemplate` (`DatabaseService.cs:46-67`, dùng ở tab "Cơ sở dữ liệu" của màn đăng nhập). `Tạo mới CSDL` có thể dùng lại; chưa có code sao lưu/phục hồi nào (`FbBackup`, `.gbk` không xuất hiện trong `Kazuko_FnB/*.cs`; `SystemConfig.cs` chỉ đọc 4 khóa cấu hình).

## 3a. Kết quả bấm thử app gốc (29/11/2026)

Bản chép `POS TAP` ở thư mục tạm, chạy `RunAsInvoker`; mã băm SHA-256 `DATA.fdb`, `DEMO.FDB`, `ONLINE.FDB` trong `POS TAP/Database` **trước và sau giống hệt**; đã xóa bản chép và các file thử.

| Thao tác | Kết quả quan sát |
|---|---|
| Hệ thống ▸ Cơ sở dữ liệu ▸ Tạo mới | Hộp "Save As", lọc `Database file (*.fdb)`, mở ở `C:\Users\Public` (không phải Documents). Gõ `tao_thu_hethong` không đuôi → ra file `.fdb` 19.505.152 byte. Hộp "Thông báo" (chữ ở mục C) chỉ nút Ok; thanh trạng thái vẫn `CSDL: DATA.fdb`. |
| ▸ Phục hồi | Hộp "Khôi phục CSDL" có dòng đỏ "Chú ý: Bạn chỉ có thể khôi phục khi ứng dụng chạy trên máy chủ". Chọn `bak_11_29_2026.gbk` (hộp Open) và đích (hộp Save As `*.fdb`) → Thực hiện (mờ tới khi đủ hai ô) → vài giây → "Quá trình khôi phục cơ sở dữ liệu đã hoàn tất!". File đích 18.358.272 byte. Bấm Thực hiện lần nữa lên đích đã có: **không hỏi**, vẫn báo hoàn tất. |
| ▸ Sao lưu | Hộp "Sao lưu CSDL", dòng đỏ tương tự. "Sao lưu tới" mở hộp Save As `*.gbk` (một **file**, không phải thư mục) → Thực hiện → "Quá trình sao lưu cơ sở dữ liệu đã hoàn tất!". File `.gbk` 12.761.600 byte. |
| Đăng xuất khỏi hệ thống | Hộp "Xác nhận": "Bạn có muốn thoát khỏi hệ thống không?", Yes (mặc định) / No. Yes → về màn Đăng nhập (đúng là đăng xuất: app không đóng). |

Kết luận quan trọng: dòng đỏ chỉ là lời nhắc; sao lưu và phục hồi **chạy được trên máy quầy dùng Firebird embedded** (Q2).

## 4. Quyết định (đã duyệt)

**A. Bỏ Công cụ nhà phát triển**: theo bảng §2. Loại nhẹ về kỹ thuật.

**B. ~~Ctrl+Q cho Thoát~~ — BỎ (Chiến 29/11, qua phiên điều phối):** không thêm Ctrl+Q; "Quản lý bán hàng" giữ Ctrl+Q như `SMENU` (xem §3).

**C. Tạo mới cơ sở dữ liệu** (khớp app gốc, §3a): hộp "Save As" (`*.fdb`), tự thêm đuôi `.fdb` nếu thiếu; tạo bằng `DatabaseService.CreateFromTemplate` (không ghi đè file có sẵn). Báo hộp "Thông báo" đúng chữ gốc: "Cơ sở dữ liệu đã được tạo thành công, bạn có chuyển kết nối sang cơ sở dữ liệu mới để sử dụng / Hệ thống chưa đặt mật khẩu cho tài khoản Admin (mật khẩu để trống). / Để đảm bảo an toàn, sau khi đăng nhập bạn cần thay đổi mật khẩu cho tài khoản Admin." Chỉ nút Ok, **không tự chuyển** sang CSDL mới (đã thấy trên app gốc: thanh trạng thái vẫn `CSDL: DATA.fdb`).

**D. Sao lưu cơ sở dữ liệu** (Chiến chốt Q2: giữ dòng đỏ như app gốc, nút vẫn chạy; gốc: giữ dòng đỏ "Chú ý: Bạn chỉ có thể sao lưu khi ứng dụng chạy trên máy chủ"): ô "Sao lưu tới" chọn bằng hộp **Save As một file `*.gbk`** (không phải thư mục: sửa lại điều ghi ở `he-thong.md` §8b), nút Thực hiện mờ tới khi chọn xong; xong báo "Quá trình sao lưu cơ sở dữ liệu đã hoàn tất!" (Firebird `FbBackup`). **Lưu ý:** app gốc vẫn **chạy được** trên máy thường dù có dòng đỏ (§3a), xem Q2.

**E. Phục hồi cơ sở dữ liệu** (khớp app gốc, §3a): hai ô File sao lưu (hộp Open `*.gbk`) và File khôi phục (hộp Save As `*.fdb`); Thực hiện mờ tới khi đủ hai ô; xong báo "Quá trình khôi phục cơ sở dữ liệu đã hoàn tất!". App gốc **không hỏi** khi đích đã có file (chạy lại vẫn báo hoàn tất). Đề xuất bản mới: vẫn **chặn đích trùng CSDL đang mở** và hỏi ghi đè khi đích đã có (khác gốc, chờ Chiến, Q8).

**F. Sao lưu tự động** (`TuDongSaoLuuDuLieu`…): tách khỏi spec này, hỏi ở Q3.

## 5. Acceptance criteria (trên bản chép DB)

- [ ] Menu Quản trị của Admin và của nhóm có đủ quyền **không** còn "Công cụ nhà phát triển"; các mục khác (Thư viện ảnh, Xóa dữ liệu, Lịch sử tương tác, Người dùng và phân quyền, Cấu hình toàn hệ thống, Giao diện chương trình) vẫn hiện như trước.
- [ ] Tab "Mẫu hóa đơn" trong Cấu hình toàn hệ thống vẫn hoạt động như trước (không chạm).
- [ ] (Đã bỏ Ctrl+Q theo Chiến 29/11.) "Quản lý bán hàng" vẫn giữ Ctrl+Q.
- [ ] Tạo mới: chọn tên chưa có → có file `.fdb`, mở được bằng `DatabaseService.TestConnection`, số bảng bằng `TEMPLATE.FDB`; chọn tên đã có → không ghi đè.
- [ ] Sao lưu CSDL đang mở → file `.gbk` > 0 byte, tên đúng mẫu; thư mục không ghi được → báo lỗi, CSDL không hỏng.
- [ ] Phục hồi file vừa sao lưu ra file mới → `COUNT(*)` các bảng chính (`SUSER`, `DMATHANG`, `TDONHANG`, `TDONHANGCHITIET`, `SCONFIG`) bằng nguồn; đích trùng CSDL đang mở bị chặn; file không phải `.gbk` báo lỗi.
- [ ] Người dùng không có quyền 3 chức năng "Cơ sở dữ liệu" không thấy mục con tương ứng (đã đúng ở `MainMenuBuilder.cs:321`).
- [ ] Không thao tác nào chạm `POS TAP/Database/DATA.fdb` gốc; kiểm bằng mã băm trước/sau.
- [ ] UI dùng token/`ThemeManager`, 100/125/150% DPI, không SQL trong View.

## 6. Chưa kiểm / rủi ro

- **Đã bấm thử app gốc 29/11 (§3a)**: Tạo mới, Sao lưu, Phục hồi, Đăng xuất. **Còn chưa kiểm:** thông báo khi lỗi (file không phải `.gbk`, đích không ghi được); "Công cụ nhà phát triển" có thật sự nằm trong menu Quản trị của app gốc không (không có trong `SMENU`; chưa mở menu Quản trị khi bấm thử); Thoát (chưa bấm thử riêng, có thể cùng hộp hỏi với Đăng xuất).
- `FbBackup`/`FbRestore` trong **bản mới** chưa thử (app gốc chạy được trên Firebird embedded thì khả thi, nhưng dùng `FirebirdSql.Data.FirebirdClient` của bản mới hay `gbak.exe` cần thử trước khi viết prompt cho agy).
- Luật giữ `SoFileSaoLuu` và thời điểm chạy tự động nằm trong `No1Lib`, chưa giải mã (`ilspycmd` theo `kinh-nghiem/app-goc.md`).
- Phục hồi là thao tác phá dữ liệu nếu đích sai: đề xuất E đã chặn đích = CSDL đang mở.
- Mật khẩu Admin rỗng, mật khẩu chữ thường: giữ như `he-thong.md`.

## 7. Câu hỏi cho Chiến (hỏi từng câu)

**Q1. ✅ Chiến: giữ đề xuất (30/11).** Chỉ bỏ mục menu trống "Công cụ nhà phát triển"; khóa "mật khẩu nhà phát triển" của tab Mẫu hóa đơn giữ nguyên.

**Q2. ✅ Chiến: "vẫn chạy" (30/11).** Giữ dòng chữ đỏ như app gốc nhưng nút Sao lưu/Phục hồi vẫn chạy được trên máy quầy (app gốc cũng vậy, §3a).

**Q3. ✅ Chiến: giữ đề xuất (30/11).** Sao lưu tự động **để sau**, spec riêng khi chốt luật giữ file.

**Q4. ✅ Chiến: "như gốc" (30/11).** Đăng xuất hỏi "Bạn có muốn thoát khỏi hệ thống không?" (caption "Xác nhận", Yes/No, mặc định **Yes**), Yes thì về màn đăng nhập. Sửa `MainForm.DoLogout` theo đó.

**Q5. ✅ Chiến chốt 29/11: không thêm Ctrl+Q cho Thoát; Quản lý bán hàng giữ Ctrl+Q.**
(Câu gốc: thêm Ctrl+Q như ảnh app gốc dù trùng "Quản lý bán hàng".)

**Q6. ✅ Đã thấy app gốc: KHÔNG tự chuyển sang CSDL mới (xong thì chỉ hiện hộp Ok).** Làm giống gốc, không cần hỏi Chiến nữa trừ khi muốn khác.
Ghi chú: app gốc hỏi trong chữ "bạn có chuyển kết nối sang cơ sở dữ liệu mới để sử dụng" nhưng chỉ có nút Ok, nên thực tế không chuyển (thanh trạng thái vẫn `CSDL: DATA.fdb`).

**Q7. ✅ Đã bấm thử app gốc 29/11** (kết quả §3a).

**Q8. ✅ Chiến: "có" (30/11).** Phục hồi vào đích đã có file thì hỏi xác nhận; đích trùng CSDL đang mở thì chặn (khác gốc có chủ ý).

## 8. Kế hoạch implement (sau khi duyệt)

1. Patch nhỏ: bỏ Công cụ nhà phát triển + ca selftest + sửa docs (loại nhẹ về kỹ thuật, vẫn do spec nặng nên đã duyệt Q1).
2. `BackupService` (`Kazuko_FnB.Services`), tầng Data cho gọi Firebird service, hộp Tạo mới / Sao lưu / Phục hồi (`Kazuko_FnB.UI/Dialogs`), đăng ký `sys.db.new|backup|restore` trong `ScreenFactory`. Mỗi file `.cs` ≤ 500 dòng. Trước khi giao agy: thử `FbBackup`/`gbak` bằng PowerShell 32-bit trên bản chép DB.
3. Đăng xuất theo Q4: đổi chữ câu hỏi và mặc định Yes (`MainForm.cs:271-294`), ca selftest. Sao lưu tự động: spec riêng (Q3: để sau).
