# Spec: Tồn kho theo ngày

- Trạng thái: **ĐÃ DUYỆT** (Claude tự duyệt 04/12/2026, chế độ vắng mặt theo yêu cầu của Chiến đêm 03/12)

**TẠM toàn bộ**: màn "Tồn kho" của app gốc không có lọc ngày (chỉ Kho, "Chỉ hiển thị mặt hàng có tồn kho <> 0", thẻ kho có Từ/Đến). Đây là phần bản mới thêm theo `viec-con-lai`, gỡ được mà không ảnh hưởng dữ liệu. Chỉ đọc.

## Làm

1. Màn Tồn kho (kể cả phần tồn nhiều kho) thêm ô "Tồn đến ngày", mặc định hôm nay.
2. Ngày = hôm nay (mặc định): kết quả phải **giống hệt hiện nay** (không thêm điều kiện ngày, để phiếu ghi ngày tương lai không đổi cách tính hiện tại).
3. Ngày trước hôm nay: cùng công thức tồn chuẩn (`ton-kho.md` §2), thêm điều kiện `TDONHANG.NGAY` < 00:00 của ngày kế tiếp. Phiếu `NGAY` rỗng không tính. Chỉ một công thức: thêm tham số cận trên vào hàm dùng chung, không chép câu SQL thứ hai.
4. Khi xem ngày trước: tiêu đề/nhãn màn ghi rõ "Tồn đến hết ngày dd/MM/yyyy"; giá trị vốn, giá trị bán vẫn tính theo **giá hiện tại**, ghi chú nhỏ trên màn. In danh sách và Xuất Excel xuất đúng số đang xem.
5. Không đổi các nơi khác đang đọc tồn (bán hàng, xuất, chuyển, kiểm kê).

## Nghiệm thu

- T1: nhập ngày D-3 số 10, xuất ngày D-1 số 4: xem D-2 ra 10, D-1 ra 6, D-4 ra 0; mặc định ra đúng như trước.
- T2: phiếu ghi 23:59 của ngày chốt được tính, 00:00 ngày sau thì không.
- T3: tồn nhiều kho và thẻ theo kho cùng theo ngày đã chọn.
- T4: không ghi gì vào CSDL; ca selftest cũ giữ tên.
