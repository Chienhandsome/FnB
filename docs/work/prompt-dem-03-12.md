Làm nốt các việc còn lại của dự án trong tối nay, chạy ở CHẾ ĐỘ VẮNG MẶT (docs/workflow-agy.md §10). Giao code cho agy theo docs/model-agy.md; sửa vặt thì tự làm và ghi rõ.

Đọc trước: CLAUDE.md, docs/viec-con-lai.md, docs/kinh-nghiem.md, docs/briefs/in-phieu.md, memory "In phiếu đang dở". git fetch origin main.

NGAY ĐẦU PHIÊN, khi tôi còn ở máy: mở bản chép app gốc (D:\Working\fnb-agy-work\_tmp\pos-tap-goc, chạy RunAsInvoker) và xin quyền điều khiển để tôi bấm cho phép.

Quyết định của tôi (03/12):
1. Tự duyệt spec, giao agy, commit và push theo chế độ vắng mặt. Điểm tiền, kho chưa rõ: chọn hướng an toàn, ghi TẠM, mở issue cho-chien.
2. Selftest chạy MỘT lần sau khi xong hết, sửa ca đỏ rồi báo cáo. Giữa chừng chỉ đọc hết diff và build; vì Test-AgyBuild/Publish-AgyFeature đòi selftest nên commit tay (như b656b26), bước selftest của §4 dồn vào cuối.
3. Số phiếu Hóa đơn nhà hàng và Bảng lương: đóng, không làm; xóa khỏi viec-con-lai.
4. Cập nhật nhanh (excel), Import định lượng: thử thêm app gốc và đọc mã; đủ thông tin thì làm, không đủ thì ghi lại và bỏ qua.
5. Sao lưu tự động: chạy lúc mở app (đăng nhập) khi đến hạn, theo cấu hình có sẵn, dùng lại cách sao lưu tay.
6. Xóa dữ liệu và Nhập dữ liệu từ hệ thống cũ: CHỈ viết spec kèm câu hỏi, không code.
7. Giao diện ST3, ST4b, ST5+: làm sau cùng, nếu còn thời gian và hạn mức.
8. In danh sách A4 đứng và Mẫu 80 bị gãy số tiền: sửa, cột số luôn đủ rộng, cột chữ co lại; Mẫu 80 vẫn bẻ chữ như gốc.
9. Phiếu kiểm kê: chỉ làm "Nhập từ excel"; "Nhập từ máy kiểm kho" giữ chưa hỗ trợ.
10. Không đóng gói bộ cài.

Thứ tự:
a. Làm nốt in phiếu (spec docs/specs/in-phieu, đã duyệt): code agy vòng 1 ở D:\Working\fnb-agy-work\in-phieu, chưa kiểm; lượt bị dừng vì bị từ chối command:Bash nên soát đủ spec trước, rồi đọc diff, build, xem bản in, push.
b. Sửa gãy số tiền khi in danh sách.
c. Nhập Excel phiếu kiểm kê; tồn theo ngày; sao lưu tự động.
d. Quản lý ghi chú pha chế; gán người dùng vào cửa hàng; các nút chưa hỗ trợ trong hộp Mặt hàng, Khu vực, Bàn; Tìm kiếm và Thuộc tính ở menu chuột phải tab dưới (giống app gốc).
e. Cập nhật nhanh, Import định lượng (mục 4).
f. Đối chiếu app gốc: làm tròn phiếu xuất, chuyển; cột app gốc dùng cho "Giảm giá tiền theo sản phẩm" (issue #50).
g. Spec Xóa dữ liệu, Nhập dữ liệu hệ cũ.
h. Giao diện (mục 7).
i. Selftest cuối (gồm 2 ca đỏ cũ: Hiển thị 0312 cột nút, KM UI bố cục PromotionEditDialog).

Không làm tối nay: HĐĐT, AppFood, Từ xa, kích hoạt bản quyền, kết nối máy chủ Firebird.

Commit thêm installer/Build-Installer.bat và docs/briefs/bo-cai-dat.md đang chưa commit.

Mỗi chức năng: cập nhật brief, viec-con-lai, hieu-qua. Cuối đêm (hoặc khi gần hết hạn mức) viết docs/bao-cao-dem-03-12-b.md: đã làm, còn lại, điểm TẠM, chưa kiểm.
