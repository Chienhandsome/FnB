# Spec: Thư mục data mặc định

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 20/12/2026)

## Bối cảnh

Lần chạy đầu app mở tab "Cơ sở dữ liệu" để người dùng tự chọn nơi lưu, rồi "Tạo dữ liệu mới" chép `Data\TEMPLATE.FDB` ra đó. Không có nơi mặc định, nên `DATA.FDB` và các file phụ cạnh nó (`DATA_HDDT.FDB`, `DATA_TRAM.FDB`, `DATA_APPFOOD.FDB`, thư mục sao lưu) hay bị rải ngoài Desktop, lẫn với file khác (ảnh máy khách, 20/12/2026).

## Mục tiêu

Một thư mục data cố định, có sẵn làm mặc định, gom toàn bộ file dữ liệu của app.

## Quyết định của Chiến (20/12/2026)

1. Vị trí mặc định: `C:\ProgramData\KAZUKO FnB\Data` (dùng chung mọi tài khoản Windows, nằm ngoài thư mục cài).
2. Bố cục phẳng: `DATA.FDB` và các file phụ cạnh nhau trong thư mục đó; sao lưu vào `Data\Backup` (giữ tên thư mục app đang dùng).
3. Máy đang chạy với `DATA.FDB` ở chỗ khác: **không đụng tới**, không tự chuyển, không gợi ý chuyển.

## Phạm vi

- Làm: đặt thư mục này làm mặc định cho "Tạo dữ liệu mới" và cho đường dẫn gợi ý lần chạy đầu; tự tạo thư mục và cấp quyền ghi; đổi nơi mặc định của thư mục sao lưu.
- KHÔNG làm: di chuyển dữ liệu máy cũ; đổi cách đặt tên file phụ (vẫn `<tên DB>_HDDT/_TRAM/_APPFOOD.FDB` cạnh DB); đổi cấu trúc `DATA.FDB`; bỏ khả năng chọn nơi khác ở tab "Cơ sở dữ liệu" (mặc định không phải bắt buộc); bộ cài không tạo file `.FDB` nào (vẫn chỉ có `TEMPLATE.FDB` cạnh exe).

## Các phần

- [nghiep-vu.md](nghiep-vu.md): quy tắc đường dẫn, quyền ghi, sao lưu, máy cũ.
- [nghiem-thu.md](nghiem-thu.md): acceptance criteria, kế hoạch implement, rủi ro / câu hỏi mở.
