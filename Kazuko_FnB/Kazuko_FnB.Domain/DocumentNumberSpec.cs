using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Kazuko_FnB.Domain
{
    /// <summary>Nơi lưu mẫu số phiếu (NOTEMPLATE) trong CSDL theo spec B.3.</summary>
    public enum DocumentNumberStorage
    {
        None = 0,
        TableDesc = 1,
        Form = 2
    }

    /// <summary>Định danh các loại chứng từ dùng bộ sinh số theo mẫu NOTEMPLATE (spec B.2, B.3).</summary>
    public enum DocumentNumberKind
    {
        Quote = 0,
        RestaurantInvoice = 1,
        Purchase = 2,
        StockExport = 3,
        StockTransfer = 4,
        StockTake = 5,
        Booking = 6,
        IncomeVoucher = 7,
        ExpenseVoucher = 8,
        DebtReceipt = 9,
        Payroll = 10,
        LoyaltyPoints = 11,
        RewardPenalty = 12,
        RepairNotice = 13
    }

    /// <summary>Nguồn duy nhất cho các mẫu số phiếu mặc định theo bảng B.3 của docs/specs/so-phieu.md.</summary>
    public static class DocumentNumberDefaults
    {
        public const string Quote = "BG(yy)/(*****)";
        public const string RestaurantInvoice = "(yy)(******)";
        public const string Purchase = "PN(yy)/(*****)";
        public const string StockExport = "PX(yy)/(*****)";
        public const string StockTransfer = "PCK(yy)/(*****)";
        public const string StockTake = "PKK(yy)/(*****)";
        public const string Booking = "DH(yy)/(*****)";
        public const string IncomeVoucher = "PT(yy)/(*****)";
        public const string ExpenseVoucher = "PC(yy)/(*****)";
        public const string DebtReceipt = "PTCN(yy)/(*****)";
        public const string Payroll = "";
        public const string LoyaltyPoints = "TG(yy)/(*****)";
        public const string RewardPenalty = "TP(yy)/(*****)";
        public const string RepairNotice = "SC(yy)/(*****)";
    }

    /// <summary>Khai báo ánh xạ một loại chứng từ sang nơi lưu NOTEMPLATE và mẫu mặc định (spec B.3).</summary>
    public sealed class DocumentNumberEntry
    {
        public DocumentNumberEntry(
            DocumentNumberKind kind,
            string label,
            DocumentNumberStorage storage,
            string storageKey,
            string defaultTemplate,
            bool inConfigTab,
            bool isEditable)
        {
            Kind = kind;
            Label = label;
            Storage = storage;
            StorageKey = storageKey;
            DefaultTemplate = defaultTemplate ?? "";
            InConfigTab = inConfigTab;
            IsEditable = isEditable;
        }

        public DocumentNumberKind Kind { get; private set; }
        public string Label { get; private set; }
        public DocumentNumberStorage Storage { get; private set; }
        public string StorageKey { get; private set; }
        public string DefaultTemplate { get; private set; }
        public bool InConfigTab { get; private set; }
        public bool IsEditable { get; private set; }
    }

    /// <summary>Một dòng hiển thị trên nhóm "Số phiếu" của màn Cấu hình toàn hệ thống.</summary>
    public sealed class NumberTemplateItem
    {
        public DocumentNumberKind Kind { get; set; }
        public string Label { get; set; }
        public string Template { get; set; }
        public bool IsEditable { get; set; }
    }

    /// <summary>Bảng tra chuẩn cho 11 dòng tab Số phiếu (đúng thứ tự spec B.2) và các chứng từ ngoài tab (B.3).</summary>
    public static class DocumentNumberCatalog
    {
        private static readonly ReadOnlyCollection<DocumentNumberEntry> AllList;
        private static readonly ReadOnlyCollection<DocumentNumberEntry> TabList;
        private static readonly Dictionary<DocumentNumberKind, DocumentNumberEntry> ByKind;

        static DocumentNumberCatalog()
        {
            var all = new List<DocumentNumberEntry>
            {
                // 11 dòng trên tab "Số phiếu" — đúng thứ tự spec B.2:
                new DocumentNumberEntry(DocumentNumberKind.Quote, "Báo giá",
                    DocumentNumberStorage.TableDesc, "TBAOGIA", DocumentNumberDefaults.Quote, true, true),
                new DocumentNumberEntry(DocumentNumberKind.RestaurantInvoice, "Hóa đơn nhà hàng",
                    DocumentNumberStorage.Form, "Hóa đơn nhà hàng", DocumentNumberDefaults.RestaurantInvoice, true, false),
                new DocumentNumberEntry(DocumentNumberKind.Purchase, "Phiếu nhập kho",
                    DocumentNumberStorage.Form, "Phiếu nhập kho", DocumentNumberDefaults.Purchase, true, true),
                new DocumentNumberEntry(DocumentNumberKind.StockExport, "Phiếu xuất kho",
                    DocumentNumberStorage.Form, "Phiếu xuất kho", DocumentNumberDefaults.StockExport, true, true),
                new DocumentNumberEntry(DocumentNumberKind.StockTransfer, "Phiếu chuyển kho",
                    DocumentNumberStorage.Form, "Phiếu chuyển kho", DocumentNumberDefaults.StockTransfer, true, true),
                new DocumentNumberEntry(DocumentNumberKind.StockTake, "Phiếu kiểm kê",
                    DocumentNumberStorage.Form, "Phiếu kiểm kê", DocumentNumberDefaults.StockTake, true, true),
                new DocumentNumberEntry(DocumentNumberKind.Booking, "Đặt hàng",
                    DocumentNumberStorage.TableDesc, "TDATHANG", DocumentNumberDefaults.Booking, true, true),
                new DocumentNumberEntry(DocumentNumberKind.IncomeVoucher, "Phiếu thu",
                    DocumentNumberStorage.Form, "Phiếu thu", DocumentNumberDefaults.IncomeVoucher, true, true),
                new DocumentNumberEntry(DocumentNumberKind.ExpenseVoucher, "Phiếu chi",
                    DocumentNumberStorage.Form, "Phiếu chi", DocumentNumberDefaults.ExpenseVoucher, true, true),
                new DocumentNumberEntry(DocumentNumberKind.DebtReceipt, "Phiếu thu công nợ",
                    DocumentNumberStorage.Form, "Phiếu thu công nợ", DocumentNumberDefaults.DebtReceipt, true, true),
                new DocumentNumberEntry(DocumentNumberKind.Payroll, "Bảng lương",
                    DocumentNumberStorage.None, null, DocumentNumberDefaults.Payroll, true, false),

                // Ngoài tab (spec B.3):
                new DocumentNumberEntry(DocumentNumberKind.LoyaltyPoints, "Tăng giảm điểm",
                    DocumentNumberStorage.TableDesc, "TTANGGIAMDIEM", DocumentNumberDefaults.LoyaltyPoints, false, false),
                new DocumentNumberEntry(DocumentNumberKind.RewardPenalty, "Thưởng phạt",
                    DocumentNumberStorage.TableDesc, "TTHUONGPHAT", DocumentNumberDefaults.RewardPenalty, false, false),
                new DocumentNumberEntry(DocumentNumberKind.RepairNotice, "Thông báo sửa chữa",
                    DocumentNumberStorage.None, null, DocumentNumberDefaults.RepairNotice, false, false)
            };

            AllList = new ReadOnlyCollection<DocumentNumberEntry>(all);
            var tab = new List<DocumentNumberEntry>();
            ByKind = new Dictionary<DocumentNumberKind, DocumentNumberEntry>();
            foreach (DocumentNumberEntry e in all)
            {
                ByKind[e.Kind] = e;
                if (e.InConfigTab)
                    tab.Add(e);
            }
            TabList = new ReadOnlyCollection<DocumentNumberEntry>(tab);
        }

        public static IList<DocumentNumberEntry> All
        {
            get { return AllList; }
        }

        public static IList<DocumentNumberEntry> TabEntries
        {
            get { return TabList; }
        }

        public static DocumentNumberEntry Get(DocumentNumberKind kind)
        {
            DocumentNumberEntry entry;
            if (!ByKind.TryGetValue(kind, out entry))
                throw new ArgumentOutOfRangeException("kind", kind, "Không tìm thấy khai báo chứng từ.");
            return entry;
        }

        public static string DefaultTemplate(DocumentNumberKind kind)
        {
            return Get(kind).DefaultTemplate;
        }
    }
}
