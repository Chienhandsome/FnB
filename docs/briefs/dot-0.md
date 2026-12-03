# Đợt 0: làm nền

03/12/2026. Base `53d57db`. **Đang dở.**

## Đã làm
- Build và selftest trên bản chép `POS TAP/Database/DATA.fdb`: 1733 đạt, 1 đỏ (KH §6, `openMs=1410`, ngưỡng 1000).
- Đo `DetailRepository.LoadTabs`: khách hàng 493/198 ms (lần đầu/lần sau), bàn 470 ms, nhà cung cấp 303 ms.
- `specs/hieu-nang-tab-duoi.md` (nháp) để giao agy sửa.
- `checklist-bam-thu.md`: mục bấm thử xếp theo luồng.

## Còn
- Spec Chiến duyệt 03/12; giao agy (`gemini-4-neon-high`) theo `workflow-agy.md`.
- Soát ảnh các màn (Claude làm, agy không được chạy app).

## Chưa kiểm
- Chưa đo bản trước tab dưới để biết phần chậm còn lại ngoài `LoadTabs`.
