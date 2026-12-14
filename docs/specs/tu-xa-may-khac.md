# Spec: Từ xa không vào được khi cài trên máy khác

- Trạng thái: **CHỜ CHIẾN DUYỆT**. Báo lỗi của sếp 14/12/2026. Base `b227e5a`. Loại: sửa lỗi + điều tra.
- Hiện tượng (Chiến): cài trên máy khác, **bật máy chủ được**, điện thoại **cùng mạng** quét QR **không vào**; nghi IP sai.

## 1. Nghi vấn từ đọc code (`Kazuko_FnB.UI/Remote/RemoteNetworkHelper.cs`)
1. **Tường lửa chỉ mở cho mạng Private/Domain**: dòng 177 `advfirewall firewall add rule ... profile=private,domain`. Máy mới cài thường để Wi-Fi/LAN ở **Public** → cổng bị chặn dù máy chủ chạy. Khả năng cao nhất.
2. **Chọn sai IP**: `GetLocalIpv4Options()` chỉ bỏ Loopback/Tunnel; card ảo (Hyper-V vEthernet, VirtualBox, VMware, WSL, VPN, Npcap) vẫn vào danh sách, QR có thể in IP card ảo. Ưu tiên card có gateway đã có, nhưng card ảo đôi khi cũng có gateway.
3. Đăng ký `urlacl`/luật tường lửa cần quyền admin: nếu lần đầu chạy không admin, có thể bước tường lửa thất bại mà vẫn báo "đang chạy" (kiểm mã trả của `netsh`).
4. Phần mềm diệt virus/tường lửa bên thứ ba (không sửa được, chỉ báo).

## 2. Làm
- **Tường lửa** (Chiến chốt 14/12): luật mở cổng cho **mọi profile** (`profile=any`, kể cả Public) kèm `remoteip=localsubnet` để chỉ máy cùng mạng LAN vào được. Luật cũ cùng tên: xóa rồi thêm lại. Kiểm mã trả của từng lệnh `netsh`; lỗi thì báo rõ bước nào hỏng, nút "Thử lại với quyền quản trị".
- **Chọn IP**: loại card ảo theo `nic.Description`/`Name` (chứa Hyper-V, vEthernet, VirtualBox, VMware, WSL, TAP, Npcap, Bluetooth, VPN...) và theo tiền tố IP `169.254.*`. Xếp ưu tiên: có gateway + Wi-Fi/Ethernet thật. Nếu còn > 1 IP, cho chọn ở tab Từ xa (nếu đã có ô chọn thì hiện rõ hơn, nhớ lựa chọn).
- **Tự kiểm**: nút "Kiểm tra kết nối" ở tab Từ xa: (a) máy chủ trả lời `http://<IP chọn>:<cổng>/` từ chính máy (không qua localhost); (b) có luật tường lửa cho cổng và profile mạng hiện tại (đọc `Get-NetConnectionProfile` hoặc `netsh advfirewall show currentprofile`); (c) IP nằm cùng dải gateway. Mỗi mục báo Đạt/Lỗi + cách sửa một câu.
- Hiện **profile mạng** (Công cộng/Riêng tư) trên tab Từ xa, cảnh báo khi Công cộng.
- Cảnh báo đổi IP (đã ghi nợ ở `viec-con-lai.md` TV quảng cáo) nếu làm cùng chỗ thì làm luôn.

## 3. Nghiệm thu
- [ ] Máy mạng **Public**, bật máy chủ: điện thoại cùng Wi-Fi vào được (bấm tay trên máy thứ hai).
- [ ] Máy có Hyper-V/VirtualBox: QR mặc định là IP Wi-Fi/LAN thật.
- [ ] `netsh` lỗi (chạy không admin): báo đúng bước, không báo "đang chạy" như bình thường.
- [ ] Nút Kiểm tra kết nối ra kết quả đúng trong 3 tình huống trên.
- [ ] Ghi vào brief: máy thử, Windows, profile mạng, kết quả từng bước.
