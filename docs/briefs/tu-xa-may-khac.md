# Brief: Từ xa không vào được khi cài trên máy khác

Spec `docs/specs/tu-xa-may-khac.md` (ĐÃ DUYỆT 14/12). Base `c92e7bf`. Patch `tu-xa-may-khac.patch`, chưa commit.

## Đã làm
- `RemoteNetworkHelper.RunNetworkSetupElevated`: một lần UAC chạy file `.cmd` quyền quản trị: xóa rồi đăng ký lại URL ACL; xóa luật tường lửa cũ cùng tên rồi thêm luật `profile=any remoteip=localsubnet`. Mã trả từng bước ghi ra file; bước nào hỏng báo đúng bước, nhắc bấm "Cài đặt mạng" để thử lại.
- Danh sách IP: bỏ card ảo theo tên/mô tả (Hyper-V, vEthernet, VirtualBox, VMware, WSL, TAP, Npcap, Bluetooth, VPN, virtual...). Máy chỉ có card ảo thì vẫn dùng card ảo. Xếp: có gateway → card Wi-Fi/Ethernet thật → IP.
- Nút "Kiểm tra" (`RemoteNetworkDiagnostics`): (a) gọi `/ping` qua IP LAN; (b) đọc tường lửa bằng COM `HNetCfg.FwPolicy2` (không cần admin): luật của cổng có bật và áp cho profile hiện tại không; (c) IP cùng dải với gateway. Mỗi dòng Đạt/Lỗi/Chưa rõ + cách sửa.
- Cảnh báo Public: đổi lời, chỉ cách sửa bằng "Cài đặt mạng" + "Kiểm tra".

## Đo trên máy dev (Windows 11 Home, Wi-Fi Intel AX201, profile Public)
- Danh sách IP: chỉ `192.168.1.131 (Wi-Fi)`; Bluetooth/Ethernet rút cáp không vào.
- Kiểm tra (máy chủ tắt): máy chủ Lỗi; tường lửa **Lỗi: luật cổng 8686 cũ không áp cho Public** (đúng lỗi sếp gặp); dải mạng Đạt.

## Chưa kiểm
- Chưa bấm "Cài đặt mạng" thật (cần UAC, người bấm). Chưa thử điện thoại vào sau khi sửa, chưa thử máy có Hyper-V/VirtualBox, chưa thử lỗi netsh khi từ chối/không đủ quyền.
- Profile mạng chỉ hiện khi là Công cộng (khung cảnh báo) và trong kết quả "Kiểm tra"; không thêm nhãn cố định khi Riêng tư.
- Cảnh báo đổi IP (TV quảng cáo) chưa làm.

## Checklist bấm tay
1. Máy Public: bật Từ xa → "Cài đặt mạng" (1 lần UAC) → báo thành công → "Kiểm tra" 3 dòng Đạt → điện thoại cùng Wi-Fi quét QR vào được.
2. Từ chối UAC: báo đã từ chối, không báo thành công.
3. Máy có Hyper-V/VirtualBox: ô IP QR mặc định là IP Wi-Fi/LAN.
