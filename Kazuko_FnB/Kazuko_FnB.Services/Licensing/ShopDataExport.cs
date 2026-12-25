using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Một trang tính cần ghi: ô là chữ, số decimal/int hoặc DateTime.</summary>
    public sealed class ExportSheet
    {
        public string Name { get; private set; }
        public string[] Headers { get; private set; }
        public List<object[]> Rows { get; private set; }

        public ExportSheet(string name, params string[] headers)
        {
            Name = name;
            Headers = headers;
            Rows = new List<object[]>();
        }

        public void Add(params object[] cells)
        {
            Rows.Add(cells);
        }
    }

    public sealed class ShopDataExportResult
    {
        public string Folder { get; set; }
        public List<string> Done { get; private set; }
        public List<string> Errors { get; private set; }

        public ShopDataExportResult()
        {
            Done = new List<string>();
            Errors = new List<string>();
        }
    }

    /// <summary>
    /// Xuất toàn bộ dữ liệu cho cửa hàng từ màn khóa (docs/specs/theo-kivaro/nghiep-vu.md §8): bản sao lưu CSDL kèm
    /// các tệp phụ và Excel. Số liệu lấy từ đúng hàm của các màn và báo cáo hiện có, không có công thức riêng.
    /// </summary>
    public sealed class ShopDataExport
    {
        private readonly UserSession _session;
        private readonly Action<string, IList<ExportSheet>> _writeExcel;
        private readonly Action<string> _progress;

        /// <param name="session">Phiên quản trị của CSDL cần xuất.</param>
        /// <param name="writeExcel">Ghi một tệp Excel (đường dẫn, các trang); nằm ở lớp UI vì thư viện Excel ở đó.</param>
        /// <param name="progress">Báo việc đang làm; gọi ở luồng nền.</param>
        public ShopDataExport(UserSession session, Action<string, IList<ExportSheet>> writeExcel, Action<string> progress)
        {
            if (session == null || !session.IsAdmin)
                throw new ArgumentException("Cần phiên quản trị.", "session");
            _session = session;
            _writeExcel = writeExcel;
            _progress = progress ?? delegate { };
        }

        /// <summary>Đăng nhập và đòi quyền quản trị; sai thì Session = null và Message nói lý do.</summary>
        public static UserSession LoginAdmin(string databasePath, string userName, string password, out string message)
        {
            LoginResult r = new LoginService().Login(databasePath, userName, password);
            message = r.Success ? (r.Session.IsAdmin ? "" : "Tài khoản này không phải quản trị nên không xuất được dữ liệu.") : r.Message;
            return r.Success && r.Session.IsAdmin ? r.Session : null;
        }

        public ShopDataExportResult Run(string parentFolder, DateTime now)
        {
            var result = new ShopDataExportResult { Folder = NewFolder(parentFolder, now) };
            SystemConfig.Reload(_session.DatabasePath);
            BackupDatabase(result);
            Excel(result, "Hàng hóa", Products);
            Excel(result, "Khách hàng", Customers);
            Excel(result, "Nhà cung cấp", Suppliers);
            Excel(result, "Tồn kho", Stock);
            Excel(result, "Công nợ", Debts);
            Excel(result, "Hóa đơn", Bills);
            Excel(result, "Thu chi", Vouchers);
            Excel(result, "Bàn và khu vực", Tables);
            Excel(result, "Đặt bàn", Bookings);
            return result;
        }

        private static string NewFolder(string parent, DateTime now)
        {
            string name = Path.Combine(parent, AppBrand.FolderName + " - Du lieu " + now.ToString("yyyy-MM-dd HHmm"));
            string folder = name;
            for (int i = 2; Directory.Exists(folder); i++)
                folder = name + " (" + i + ")";
            Directory.CreateDirectory(folder);
            return folder;
        }

        private void BackupDatabase(ShopDataExportResult result)
        {
            _progress("Đang sao lưu cơ sở dữ liệu...");
            string target = Path.Combine(result.Folder, Path.GetFileNameWithoutExtension(_session.DatabasePath) + ".gbk");
            DatabaseOperationResult r = new DatabaseMaintenanceService().Backup(_session.DatabasePath, target);
            if (!r.Success)
            {
                result.Errors.Add(Path.GetFileName(target) + ": " + r.Message);
                return;
            }
            result.Done.Add(Path.GetFileName(target));
            // Tệp phụ hỏng không làm hỏng bản chính nhưng phải nói ra.
            result.Errors.AddRange((r.Message ?? "").Split('\n').Select(l => l.Trim())
                .Where(l => l.StartsWith("Không sao lưu được", StringComparison.Ordinal)));
        }

        private void Excel(ShopDataExportResult result, string name, Func<IList<ExportSheet>> read)
        {
            string file = name + ".xlsx";
            _progress("Đang xuất " + file + "...");
            try
            {
                _writeExcel(Path.Combine(result.Folder, file), read());
                result.Done.Add(file);
            }
            catch (Exception ex)
            {
                // Hỏng một tệp thì vẫn xuất các tệp còn lại và báo rõ tệp nào.
                result.Errors.Add(DatabaseMaintenanceService.ShortErrorMessage(file, ex));
            }
        }

        // ------------------------------------------------------------------ từng tệp

        private string Db { get { return _session.DatabasePath; } }

        private IList<ExportSheet> Products()
        {
            var s = new ExportSheet("Hàng hóa", "Mã", "Tên", "Nhóm", "Loại", "ĐVT", "ĐVT lớn", "Quy đổi", "Giá bán", "Giá bán 2",
                "Giá bán 3", "Giá bán 4", "Giá nhập", "Giá vốn", "Tồn tối thiểu", "Mã vạch", "Ghi chú");
            foreach (ProductRow p in new ProductRepository(Db).LoadProducts())
                s.Add(p.Code, p.Name, p.GroupName, p.TypeName, p.UnitName, p.BigUnitName, p.QuyDoi, p.SellPrice, p.SellPrice2,
                    p.SellPrice3, p.SellPrice4, p.BuyPrice, p.CostPrice, p.MinStock, p.Barcode, p.Note);
            return new[] { s };
        }

        private IList<ExportSheet> Customers()
        {
            var s = new ExportSheet("Khách hàng", "Mã", "Tên", "Nhóm", "Điện thoại", "Địa chỉ", "Tỉnh thành", "Email", "Mã số thuế",
                "Ngày sinh", "Ghi chú");
            foreach (CustomerRow c in new CustomerRepository(Db).LoadCustomers())
                s.Add(c.Code, c.Name, c.GroupName, c.Phone, c.Address, c.ProvinceName, c.Email, c.TaxCode, c.Birthday, c.Note);
            return new[] { s };
        }

        private IList<ExportSheet> Suppliers()
        {
            var s = new ExportSheet("Nhà cung cấp", "Mã", "Tên", "Nhóm", "Điện thoại", "Địa chỉ", "Email", "Website", "Mã số thuế", "Ghi chú");
            foreach (SupplierRow c in new SupplierService(_session).LoadAll())
                s.Add(c.Code, c.Name, c.GroupName, c.Phone, c.Address, c.Email, c.Website, c.TaxCode, c.Note);
            return new[] { s };
        }

        private IList<ExportSheet> Stock()
        {
            var s = new ExportSheet("Tồn kho", "Kho", "Mã", "Tên", "Nhóm", "ĐVT", "Số lượng tồn", "Tồn theo 2 ĐVT", "Giá nhập", "Giá vốn",
                "Giá bán", "Giá trị vốn", "Giá trị bán");
            var service = new InventoryService(_session);
            foreach (WarehouseRow w in service.LoadAllowedWarehouses())
                foreach (InventoryItemRow i in service.LoadWarehouseItems(w.Id))
                    s.Add(w.Name, i.Code, i.Name, i.GroupName, i.UnitName, i.StockQuantity, i.TwoUnitDisplay, i.BuyPrice, i.CostPrice,
                        i.SellPrice, i.CostValue, i.SellValue);
            return new[] { s };
        }

        private IList<ExportSheet> Debts()
        {
            return new[] { Debt("Khách hàng nợ", DebtPartyKind.Customer), Debt("Nợ nhà cung cấp", DebtPartyKind.Supplier) };
        }

        private ExportSheet Debt(string name, DebtPartyKind kind)
        {
            var s = new ExportSheet(name, "Mã", "Tên", "Nhóm", "Điện thoại", "Địa chỉ", "Còn nợ");
            foreach (DebtPartnerRow d in new DebtService(_session).LoadPartnerDebts(kind))
                s.Add(d.Code, d.Name, d.GroupName, d.Phone, d.Address, d.RemainingDebt);
            return s;
        }

        private IList<ExportSheet> Bills()
        {
            var heads = new ExportSheet("Hóa đơn", "Số hóa đơn", "Ngày", "Bàn", "Giờ vào", "Giờ ra", "Giờ thanh toán", "Khách hàng",
                "Thu ngân", "Tiền hàng chưa giảm", "Giảm giá mặt hàng", "Giảm giá hóa đơn", "Tiền giờ", "Giảm giá giờ", "Phí dịch vụ",
                "Thuế", "Tổng cộng", "Tiền mặt", "Thẻ", "Chuyển khoản", "Voucher", "Trừ tích lũy", "Thẻ trả trước", "Đặt trước",
                "Công nợ", "Ghi chú");
            var lines = new ExportSheet("Chi tiết", "Số hóa đơn", "Ngày", "Mặt hàng", "ĐVT", "Số lượng", "Đơn giá", "% giảm", "Thành tiền", "Ghi chú");
            var repo = new RevenueReportRepository(Db);
            var all = new BillReportScope
            {
                FromDate = new DateTime(1900, 1, 1),
                ToDate = new DateTime(9000, 1, 1),
                StoreId = "",
                UserId = _session.UserId,
                IsAdmin = true
            };
            Dictionary<string, List<RevenueBillLine>> linesByBill = repo.LoadLinesByBill(all);
            foreach (RevenueBillRow b in repo.LoadBills(all))
            {
                heads.Add(b.Name, b.Ngay, b.TableName, b.StartTime, b.EndTime, b.PaidTime, b.CustomerName, b.PaidBy, b.TienHangChuaGiam,
                    b.GiamGiaMatHang, b.TienGiamGia, b.TienGio, b.TienGiamGiaGio, b.PhiDichVu, b.TienThue, b.TongCong, b.TienMat, b.The,
                    b.ChuyenKhoan, b.Voucher, b.TruTichLuy, b.TheTraTruoc, b.DatTruoc, b.CongNo, b.Note);
                List<RevenueBillLine> billLines;
                if (!linesByBill.TryGetValue(b.Id, out billLines))
                    continue;
                foreach (RevenueBillLine l in billLines)
                    lines.Add(b.Name, b.Ngay, l.ItemName, l.UnitName, l.Quantity, l.UnitPrice, l.DiscountRate, l.Amount, l.Note);
            }
            return new[] { heads, lines };
        }

        private IList<ExportSheet> Vouchers()
        {
            return new[] { Voucher("Phiếu thu", VoucherKind.Income), Voucher("Phiếu chi", VoucherKind.Expense) };
        }

        private ExportSheet Voucher(string name, VoucherKind kind)
        {
            var s = new ExportSheet(name, "Số phiếu", "Ngày", "Cửa hàng", "Lý do", "Đối tượng", "Số tiền", "Chuyển khoản", "Tài khoản",
                "Diễn giải", "Ghi chú", "Người lập");
            foreach (VoucherRow v in new VoucherService(_session).LoadList(new VoucherFilter { Kind = kind }))
                s.Add(v.Name, v.Date, v.StoreName, v.ReasonName, v.ObjectName, v.Amount, v.Transfer ? "x" : "", v.BankAccountName,
                    v.Description, v.Note, v.CreatedByName);
            return s;
        }

        private IList<ExportSheet> Tables()
        {
            var tables = new ExportSheet("Bàn", "Tên bàn", "Khu vực", "Loại", "Ghi chú");
            foreach (RoomRow r in new RoomRepository(Db).LoadRooms())
                tables.Add(r.Name, r.AreaName, r.RoomTypeName, r.Note);
            var areas = new ExportSheet("Khu vực", "Tên khu vực", "Kho", "Ghi chú");
            foreach (AreaRow a in new AreaRepository(Db).LoadAll())
                areas.Add(a.Name, a.WarehouseName, a.Note);
            return new[] { tables, areas };
        }

        private IList<ExportSheet> Bookings()
        {
            var s = new ExportSheet("Đặt bàn", "Số phiếu", "Ngày", "Tên khách", "Điện thoại", "Địa chỉ", "Bàn", "Từ giờ", "Đến giờ",
                "Phương thức", "Mục đích", "Tiền hàng", "Giảm giá", "Tổng cộng", "Ghi chú");
            foreach (BookingListRow b in new BookingRepository(Db).LoadBookings(null))
                s.Add(b.Name, b.Ngay, b.TenKhach, b.DienThoai, b.DiaChi, b.RoomName, b.TuGio, b.DenGio, b.MethodName, b.PurposeName,
                    b.TienHang, b.TienGiamGia, b.TongCong, b.Note);
            return new[] { s };
        }
    }
}
