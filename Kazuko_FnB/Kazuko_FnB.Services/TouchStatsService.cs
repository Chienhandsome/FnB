using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Hàm thuần tính tổng, định dạng tiền và kiểm quyền cho màn Thống kê cảm ứng (POS cảm ứng mốc 2).
    /// Tách khỏi DB và UI để selftest kiểm trực tiếp được.
    /// </summary>
    public static class TouchStatsCalculator
    {
        /// <summary>
        /// Tính đủ các ô tổng theo đúng công thức gốc:
        /// - TIENMAT, CHUYENKHOAN, THE (ATM), VOUCHER, THETRATRUOC, TRUTICHLUY, CONGNO, TIENTHANHTOAN: tổng từng cột trên danh sách hóa đơn.
        /// - THU CHI = tổng THU - tổng CHI.
        /// - TỔNG = TIENMAT + THE + CHUYENKHOAN + tổng THU - tổng CHI (KHÔNG cộng voucher, thẻ trả trước, trừ tích lũy, công nợ).
        /// </summary>
        public static TouchStatsSummary ComputeSummary(
            IList<TouchStatsBillRow> bills,
            IList<TouchStatsCashFlowRow> cashFlows)
        {
            var s = new TouchStatsSummary();
            if (bills != null)
            {
                for (int i = 0; i < bills.Count; i++)
                {
                    TouchStatsBillRow b = bills[i];
                    if (b == null)
                        continue;
                    s.TienMat += b.TienMat;
                    s.ChuyenKhoan += b.ChuyenKhoan;
                    s.TruTichLuy += b.TruTichLuy;
                    s.Voucher += b.Voucher;
                    s.The += b.The;
                    s.TheTraTruoc += b.TheTraTruoc;
                    s.CongNo += b.CongNo;
                    s.TienThanhToan += b.TienThanhToan;
                }
            }

            if (cashFlows != null)
            {
                for (int i = 0; i < cashFlows.Count; i++)
                {
                    TouchStatsCashFlowRow c = cashFlows[i];
                    if (c == null)
                        continue;
                    s.TongThu += c.Thu;
                    s.TongChi += c.Chi;
                }
            }

            s.ThuChi = s.TongThu - s.TongChi;
            s.Tong = s.TienMat + s.The + s.ChuyenKhoan + s.TongThu - s.TongChi;
            return s;
        }

        /// <summary>Định dạng số tiền: n2 khi cấu hình GiaBanLeUsd bật, ngược lại n0 (độc lập locale Windows).</summary>
        public static string FormatMoney(decimal value, bool isUsd)
        {
            return value.ToString(isUsd ? "n2" : "n0", NumberInput.ViFormat);
        }

        /// <summary>Quyền XEM chức năng ThongKeTrongSuDungDichVu (bật/tắt nút Thống kê trên sơ đồ bàn).</summary>
        public static bool CanViewStats(UserSession session)
        {
            if (session == null)
                return false;
            if (session.IsAdmin)
                return true;
            if (session.Permissions == null)
                return false;
            return (session.Permissions.ModeById(ServiceOrderConstants.FuncThongKe) & RoleModes.View) == RoleModes.View;
        }

        private static bool HasViewMode(UserSession session, string functionId)
        {
            if (session == null)
                return false;
            if (session.IsAdmin)
                return true;
            if (session.Permissions == null)
                return false;
            return (session.Permissions.ModeById(functionId) & RoleModes.View) == RoleModes.View;
        }

        /// <summary>Gốc nhà hàng: F9 mở được khi có quyền xem ThongKeTrongSuDungDichVu hoặc InLaiBill.</summary>
        public static bool CanOpenServiceStats(UserSession session)
        {
            return HasViewMode(session, ServiceOrderConstants.FuncThongKe)
                || HasViewMode(session, ServiceOrderConstants.FuncInLaiBill);
        }

        /// <summary>Quyền xem "Xem thống kê của các tài khoản khác" (hiện ô chọn tài khoản).</summary>
        public static bool CanViewOtherAccounts(UserSession session)
        {
            return HasViewMode(session, ServiceOrderConstants.FuncXemThongKeTaiKhoanKhac);
        }

        /// <summary>
        /// Thiếu quyền xem ThongKeTrongSuDungDichVu: các cột tiền của hóa đơn về 0 ngay lúc đọc,
        /// không có mặt hàng, thu chi và các ô tổng (gốc ẩn 2 tab, khung tổng và nút In).
        /// </summary>
        public static void MaskMoney(TouchStatsData data)
        {
            if (data == null)
                return;
            foreach (TouchStatsBillRow b in data.Bills)
            {
                b.TongCong = 0m; b.TienHang = 0m; b.KhachDua = 0m; b.TraLai = 0m;
                b.TienThanhToan = 0m; b.Voucher = 0m; b.TheTraTruoc = 0m; b.TruTichLuy = 0m;
                b.TienMat = 0m; b.ChuyenKhoan = 0m; b.The = 0m; b.CongNo = 0m;
            }
            data.CashFlows = new List<TouchStatsCashFlowRow>();
            data.Items = new List<TouchStatsItemRow>();
            data.Summary = new TouchStatsSummary();
        }

        /// <summary>Quyền DÙNG chức năng ThongKeTrongSuDungDichVu (thiếu thì yêu cầu đăng nhập lại quyền).</summary>
        public static bool CanUseStats(UserSession session)
        {
            return TableService.HasFunction(session, ServiceOrderConstants.FuncThongKe);
        }
    }

    /// <summary>
    /// Dịch vụ chỉ đọc cho màn Thống kê cảm ứng: lấy dữ liệu theo đúng tài khoản đang đăng nhập và ngày chọn.
    /// </summary>
    public sealed class TouchStatsService
    {
        private readonly UserSession _session;
        private readonly TouchStatsRepository _repo;

        public TouchStatsService(UserSession session)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            if (string.IsNullOrEmpty(session.DatabasePath))
                throw new ArgumentException("Chưa có đường dẫn cơ sở dữ liệu.", "session");
            _session = session;
            _repo = new TouchStatsRepository(session.DatabasePath);
        }

        public UserSession Session
        {
            get { return _session; }
        }

        public DateTime GetServerDate()
        {
            return _repo.GetServerDate();
        }

        public DateTime GetServerTimestamp()
        {
            return _repo.GetServerTimestamp();
        }

        public bool CanViewPrice()
        {
            return TableService.HasFunction(_session, ServiceOrderConstants.FuncXemDonGia);
        }

        public bool IsUsdMode()
        {
            return SystemConfig.GiaBanLeUsd;
        }

        /// <summary>Tải hóa đơn, thu chi, mặt hàng và tính tổng cho ĐÚNG tài khoản đang đăng nhập và ngày chọn.</summary>
        public TouchStatsData LoadForCurrentUser(DateTime selectedDate)
        {
            TouchStatsData data = _repo.LoadData(selectedDate.Date, _session.UserId);
            data.Summary = TouchStatsCalculator.ComputeSummary(data.Bills, data.CashFlows);
            return data;
        }

        /// <summary>Tải thống kê của một tài khoản bất kỳ (màn desktop). canSeeMoney = quyền xem ThongKeTrongSuDungDichVu.</summary>
        public TouchStatsData LoadForUser(DateTime selectedDate, string userId, bool canSeeMoney)
        {
            TouchStatsData data = _repo.LoadData(selectedDate.Date, userId);
            if (canSeeMoney)
                data.Summary = TouchStatsCalculator.ComputeSummary(data.Bills, data.CashFlows);
            else
                TouchStatsCalculator.MaskMoney(data);
            return data;
        }

        public List<LookupItem> LoadUsers()
        {
            return _repo.LoadUsers();
        }

        /// <summary>Tải danh sách dòng món của một hóa đơn đã thanh toán để hiển thị ở khung chi tiết.</summary>
        public List<ServiceOrderLine> LoadBillLines(string billId)
        {
            return _repo.LoadBillLines(billId);
        }
    }
}
