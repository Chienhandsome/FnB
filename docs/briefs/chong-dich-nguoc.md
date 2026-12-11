# Brief: Chống dịch ngược (chưa làm, mới bàn)

Ngày 11/12/2026, base `5ec19d1`. Chưa có spec, chưa sửa code.

## Chiến chốt
- Mục tiêu: đối thủ không dễ đưa `setup.exe` hoặc thư mục cài cho AI để rút nghiệp vụ.
- Làm khi app đã xong. Ngân sách 0đ.

## Đã kiểm
- `Data\TEMPLATE.FDB` (bản chép trong `bin\Release`) còn khoảng 1,8 MB mã app gốc dạng chữ rõ: `SFORM.CODE` 105 dòng (1,27 MB), `TSCODE` 25, `STABLEDESC.CODE` 20, `SREPORT.SQL` 36, `SREPORT.CODE` 17, cùng `DESIGNCODE`, `CLIENTCODE`, `SERVERCODE`.
- Code app mới (trừ `Diagnostics`): tìm không thấy chỗ đọc các cột mã trên. App vẫn đọc `STEMPLATE`, `SREPORTTEMPLATE`, `SMENU` và bố cục, tham số trong `SFORM`, `SREPORT`, `STABLEDESC`.
- Mẫu in/báo cáo (64 + 38): không thấy `ScriptText` FastReport dài.
- Mã selftest được biên dịch vào exe Release. Bộ cài đã loại `.pdb`.

## Việc khi làm (theo thứ tự)
1. Xóa nội dung các cột mã trong `TEMPLATE.FDB` của bộ cài, rồi `gbak` backup/restore để bỏ dữ liệu cũ, quét lại.
2. Loại `Diagnostics\SelfTest*` khỏi bản Release.
3. Obfuscate 5 file của mình bằng ConfuserEx2 (lỗi hoặc antivirus báo nhầm thì Obfuscar), gắn vào `installer/Build-Installer.ps1`.
4. Thử tay: lưới dữ liệu, in ấn, JSON (AppFood, HĐĐT, từ xa).

## Giới hạn và chưa kiểm
- Chưa chạy app mới trên DB đã dọn.
- Không dọn DB khách đang dùng chung với app gốc (app gốc cần các cột mã).
- Không chống được người chạy app rồi dò kết quả. Tỉ lệ ngăn được chưa đo.
