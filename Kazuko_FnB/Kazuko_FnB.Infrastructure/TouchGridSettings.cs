using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Infrastructure
{
    /// <summary>Căn ngang của một cột khi vẽ ô lưới POS cảm ứng.</summary>
    public enum TouchGridColumnAlign
    {
        Left = 0,
        Right = 1
    }

    /// <summary>Thiết lập hiển thị cho một cột của lưới cảm ứng (không phụ thuộc UI).</summary>
    public sealed class TouchGridColumnConfig
    {
        public string FieldName { get; set; }
        public string Caption { get; set; }
        public string ShortCaption { get; set; }
        public TouchGridColumnAlign Align { get; set; }
        public bool Visible { get; set; }
        public int Order { get; set; }
        /// <summary>Màu chữ ARGB; 0 = dùng màu chữ tự động tương phản theo nền.</summary>
        public int ForeColorArgb { get; set; }
        public bool Bold { get; set; }
        public bool Italic { get; set; }
        public float FontSize { get; set; }

        public TouchGridColumnConfig()
        {
            FieldName = "";
            Caption = "";
            ShortCaption = "";
            Align = TouchGridColumnAlign.Left;
            Visible = true;
            FontSize = TouchGridConfig.DefaultFontSize;
        }

        public string EffectiveCaption
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(ShortCaption))
                    return ShortCaption.Trim();
                if (!string.IsNullOrWhiteSpace(Caption))
                    return Caption.Trim();
                return FieldName ?? "";
            }
        }

        public TouchGridColumnConfig Clone()
        {
            return new TouchGridColumnConfig
            {
                FieldName = FieldName ?? "",
                Caption = Caption ?? "",
                ShortCaption = ShortCaption ?? "",
                Align = Align,
                Visible = Visible,
                Order = Order,
                ForeColorArgb = ForeColorArgb,
                Bold = Bold,
                Italic = Italic,
                FontSize = FontSize
            };
        }
    }

    /// <summary>
    /// Thiết lập một lưới POS cảm ứng (số dòng, số cột, màu ô mặc định, hiện tiêu đề, danh sách cột).
    /// Lưu theo từng máy cạnh settings.txt, không phụ thuộc UI.
    /// </summary>
    public sealed class TouchGridConfig
    {
        public const int MinDimension = 1;
        public const int MaxDimension = 20;
        public const float MinFontSizeExclusive = 5f;
        public const float MaxFontSize = 72f;
        public const float DefaultFontSize = 10f;

        public string GridKey { get; set; }
        public int RowCount { get; set; }
        public int ColumnCount { get; set; }
        /// <summary>Màu nền ô mặc định ARGB; 0 = giữ màu mặc định của lưới.</summary>
        public int CellBackColorArgb { get; set; }
        public bool ShowHeader { get; set; }
        public List<TouchGridColumnConfig> Columns { get; set; }

        public TouchGridConfig()
        {
            GridKey = "";
            RowCount = 5;
            ColumnCount = 1;
            Columns = new List<TouchGridColumnConfig>();
        }

        public static int ClampDimension(int value)
        {
            if (value < MinDimension) return MinDimension;
            if (value > MaxDimension) return MaxDimension;
            return value;
        }

        public static float ClampFontSize(float value, float fallback)
        {
            float safeFallback = fallback > MinFontSizeExclusive && fallback <= MaxFontSize ? fallback : DefaultFontSize;
            if (float.IsNaN(value) || float.IsInfinity(value) || value <= MinFontSizeExclusive)
                return safeFallback;
            if (value > MaxFontSize)
                return MaxFontSize;
            return value;
        }

        public TouchGridConfig Clone()
        {
            var copy = new TouchGridConfig
            {
                GridKey = GridKey ?? "",
                RowCount = RowCount,
                ColumnCount = ColumnCount,
                CellBackColorArgb = CellBackColorArgb,
                ShowHeader = ShowHeader,
                Columns = new List<TouchGridColumnConfig>(Columns != null ? Columns.Count : 0)
            };
            if (Columns != null)
            {
                for (int i = 0; i < Columns.Count; i++)
                {
                    if (Columns[i] != null)
                        copy.Columns.Add(Columns[i].Clone());
                }
            }
            return copy;
        }

        public List<TouchGridColumnConfig> GetOrderedVisibleColumns()
        {
            var list = new List<TouchGridColumnConfig>();
            if (Columns == null)
                return list;
            for (int i = 0; i < Columns.Count; i++)
            {
                TouchGridColumnConfig c = Columns[i];
                if (c != null && c.Visible)
                    list.Add(c);
            }
            list.Sort((a, b) => a.Order.CompareTo(b.Order));
            return list;
        }
    }

    /// <summary>Khóa và bộ thiết lập mặc định cho các lưới POS cảm ứng theo banh-rang.md §1, ghi-chu.md §1 và banh-rang-2.md §1.</summary>
    public static class TouchGridDefaults
    {
        public const string KeyArea = "touch.area";
        public const string KeyTable = "touch.table";
        public const string KeyGroup = "touch.group";
        public const string KeyItem = "touch.item";
        public const string KeyOrderLine = "touch.orderLine";
        public const string KeyLineNote = "touch.lineNote";
        public const string KeyOpenBills = "touch.openBills";
        public const string KeyStatsBills = "touch.statsBills";
        public const string KeyStatsLines = "touch.statsLines";
        public const string KeySearchItem = "touch.searchItem";
        public const string KeyCustomers = "touch.customers";

        public const string KeyStock = "touch.stock";

        public const string FieldMaKhach = "MAKHACH";
        public const string FieldName = "NAME";
        public const string FieldBan = "BAN";
        public const string FieldTongTien = "TONGTIEN";
        public const string FieldTongCong = "TONGCONG";
        public const string FieldGiaBan = "GIABAN";
        public const string FieldDonGia = "DONGIA";
        public const string FieldSoLuong = "SOLUONG";
        public const string FieldTenHang = "TENHANG";
        public const string FieldGhiChu = "GHICHU";
        public const string FieldTiLeGiamGia = "TILEGIAMGIA";
        public const string FieldThanhTien = "THANHTIEN";

        /// <summary>
        /// Người dùng có đổi cách trình bày cột (hiện tiêu đề, cột, thứ tự, căn, chữ) so với mặc định hay không.
        /// Chỉ đổi số dòng, số cột, màu ô thì lưới vẫn vẽ theo kiểu mặc định (banh-rang.md §1).
        /// </summary>
        public static bool HasCustomColumns(TouchGridConfig config)
        {
            if (config == null)
                return false;
            TouchGridConfig def = null;
            if (config.GridKey == KeyArea) def = CreateAreaDefault();
            else if (config.GridKey == KeyTable) def = CreateTableDefault();
            else if (config.GridKey == KeyGroup) def = CreateGroupDefault();
            else if (config.GridKey == KeyItem) def = CreateItemDefault();
            else if (config.GridKey == KeyOrderLine) def = CreateOrderLineDefault();
            else if (config.GridKey == KeyLineNote) def = CreateLineNoteDefault();
            else if (config.GridKey == KeyOpenBills) def = CreateOpenBillsDefault();
            else if (config.GridKey == KeyStatsBills) def = CreateStatsBillsDefault();
            else if (config.GridKey == KeyStatsLines) def = CreateStatsLinesDefault();
            else if (config.GridKey == KeySearchItem) def = CreateSearchItemDefault();
            else if (config.GridKey == KeyCustomers) def = CreateCustomersDefault();
            else if (config.GridKey == KeyStock) def = CreateStockDefault();
            if (def == null || config.ShowHeader)
                return true;

            List<TouchGridColumnConfig> a = config.GetOrderedVisibleColumns();
            List<TouchGridColumnConfig> b = def.GetOrderedVisibleColumns();
            if (a.Count != b.Count)
                return true;
            for (int i = 0; i < a.Count; i++)
            {
                TouchGridColumnConfig x = a[i], y = b[i];
                if (x.FieldName != y.FieldName || x.Align != y.Align || x.ForeColorArgb != y.ForeColorArgb
                    || x.Bold != y.Bold || x.Italic != y.Italic || Math.Abs(x.FontSize - y.FontSize) > 0.01f
                    || !string.IsNullOrWhiteSpace(x.ShortCaption))
                    return true;
            }
            return false;
        }

        public static TouchGridConfig CreateAreaDefault()
        {
            return new TouchGridConfig
            {
                GridKey = KeyArea,
                RowCount = 5,
                ColumnCount = 1,
                Columns = new List<TouchGridColumnConfig>
                {
                    MakeCol(FieldName, "Khu vực", TouchGridColumnAlign.Left, 0, true, 10f)
                }
            };
        }

        public static TouchGridConfig CreateTableDefault()
        {
            return new TouchGridConfig
            {
                GridKey = KeyTable,
                RowCount = 5,
                ColumnCount = 3,
                Columns = new List<TouchGridColumnConfig>
                {
                    MakeCol(FieldName, "Bàn", TouchGridColumnAlign.Left, 0, true, 11f)
                }
            };
        }

        public static TouchGridConfig CreateGroupDefault()
        {
            return new TouchGridConfig
            {
                GridKey = KeyGroup,
                RowCount = 8,
                ColumnCount = 1,
                Columns = new List<TouchGridColumnConfig>
                {
                    MakeCol(FieldName, "Nhóm", TouchGridColumnAlign.Left, 0, true, 9.5f)
                }
            };
        }

        public static TouchGridConfig CreateItemDefault()
        {
            return new TouchGridConfig
            {
                GridKey = KeyItem,
                RowCount = 8,
                ColumnCount = 2,
                Columns = new List<TouchGridColumnConfig>
                {
                    MakeCol(FieldName, "Mặt hàng", TouchGridColumnAlign.Left, 0, true, 10.5f),
                    MakeCol(FieldGiaBan, "Giá bán", TouchGridColumnAlign.Right, 1, true, 10.5f)
                }
            };
        }

        public static TouchGridConfig CreateOrderLineDefault()
        {
            return new TouchGridConfig
            {
                GridKey = KeyOrderLine,
                RowCount = 6,
                ColumnCount = 1,
                Columns = new List<TouchGridColumnConfig>
                {
                    MakeCol(FieldDonGia, "Đơn giá", TouchGridColumnAlign.Left, 0, false, 9.5f),
                    MakeCol(FieldSoLuong, "Số lượng", TouchGridColumnAlign.Left, 1, true, 9.5f),
                    MakeCol(FieldTenHang, "Tên hàng", TouchGridColumnAlign.Left, 2, true, 10f),
                    MakeCol(FieldGhiChu, "Ghi chú", TouchGridColumnAlign.Left, 3, false, 9f),
                    MakeCol(FieldTiLeGiamGia, "Giảm giá %", TouchGridColumnAlign.Left, 4, false, 9f),
                    MakeCol(FieldThanhTien, "Thành tiền", TouchGridColumnAlign.Left, 5, true, 10f)
                }
            };
        }

        public static TouchGridConfig CreateLineNoteDefault()
        {
            return new TouchGridConfig
            {
                GridKey = KeyLineNote,
                RowCount = 5,
                ColumnCount = 4,
                Columns = new List<TouchGridColumnConfig>
                {
                    MakeCol(FieldName, "Tên ghi chú", TouchGridColumnAlign.Left, 0, true, 10f)
                }
            };
        }

        public static TouchGridConfig CreateOpenBillsDefault()
        {
            return new TouchGridConfig
            {
                GridKey = KeyOpenBills,
                RowCount = 5,
                ColumnCount = 2,
                Columns = new List<TouchGridColumnConfig>
                {
                    MakeCol(FieldName, "Bàn", TouchGridColumnAlign.Left, 0, true, 11f),
                    MakeCol(FieldTongTien, "Tổng tiền", TouchGridColumnAlign.Right, 1, true, 11f)
                }
            };
        }

        public static TouchGridConfig CreateStatsBillsDefault()
        {
            return new TouchGridConfig
            {
                GridKey = KeyStatsBills,
                RowCount = 8,
                ColumnCount = 2,
                Columns = new List<TouchGridColumnConfig>
                {
                    MakeCol(FieldName, "Số hóa đơn", TouchGridColumnAlign.Left, 0, true, 10f),
                    MakeCol(FieldBan, "Bàn", TouchGridColumnAlign.Left, 1, false, 9f),
                    MakeCol(FieldTongCong, "Tổng cộng", TouchGridColumnAlign.Right, 2, true, 10f)
                }
            };
        }

        public static TouchGridConfig CreateStatsLinesDefault()
        {
            return new TouchGridConfig
            {
                GridKey = KeyStatsLines,
                RowCount = 8,
                ColumnCount = 1,
                Columns = new List<TouchGridColumnConfig>
                {
                    MakeCol(FieldDonGia, "Đơn giá", TouchGridColumnAlign.Left, 0, false, 9.5f),
                    MakeCol(FieldSoLuong, "Số lượng", TouchGridColumnAlign.Left, 1, true, 9.5f),
                    MakeCol(FieldTenHang, "Tên hàng", TouchGridColumnAlign.Left, 2, true, 10f),
                    MakeCol(FieldGhiChu, "Ghi chú", TouchGridColumnAlign.Left, 3, false, 9f),
                    MakeCol(FieldTiLeGiamGia, "Giảm giá %", TouchGridColumnAlign.Left, 4, false, 9f),
                    MakeCol(FieldThanhTien, "Thành tiền", TouchGridColumnAlign.Left, 5, true, 10f)
                }
            };
        }

        public static TouchGridConfig CreateSearchItemDefault()
        {
            return new TouchGridConfig
            {
                GridKey = KeySearchItem,
                RowCount = 5,
                ColumnCount = 4,
                Columns = new List<TouchGridColumnConfig>
                {
                    MakeCol(FieldName, "Mặt hàng", TouchGridColumnAlign.Left, 0, true, 10f),
                    MakeCol(FieldGiaBan, "Giá bán", TouchGridColumnAlign.Right, 1, true, 10f)
                }
            };
        }

        public static TouchGridConfig CreateCustomersDefault()
        {
            return new TouchGridConfig
            {
                GridKey = KeyCustomers,
                RowCount = 4,
                ColumnCount = 4,
                Columns = new List<TouchGridColumnConfig>
                {
                    MakeCol(FieldMaKhach, "Mã khách", TouchGridColumnAlign.Left, 0, true, 10f),
                    MakeCol(FieldName, "Tên khách hàng", TouchGridColumnAlign.Right, 1, true, 10f)
                }
            };
        }

        /// <summary>Lưới Tồn kho cảm ứng: tên cột giống màn desktop.</summary>
        public static TouchGridConfig CreateStockDefault()
        {
            return new TouchGridConfig
            {
                GridKey = KeyStock,
                RowCount = 9,
                ColumnCount = 1,
                Columns = new List<TouchGridColumnConfig>
                {
                    MakeCol("CODE", "Mã hàng", TouchGridColumnAlign.Left, 0, false, 9.5f),
                    MakeCol(FieldName, "Tên mặt hàng", TouchGridColumnAlign.Left, 1, true, 10f),
                    MakeCol("DVT", "ĐVT", TouchGridColumnAlign.Left, 2, false, 9.5f),
                    MakeCol("TON", "Tồn kho", TouchGridColumnAlign.Right, 3, true, 10f),
                    MakeCol("TON2", "Tồn 2 ĐVT", TouchGridColumnAlign.Left, 4, false, 9.5f),
                    MakeCol("TONTOITHIEU", "Tồn tối thiểu", TouchGridColumnAlign.Right, 5, false, 9.5f),
                    MakeCol("GIANHAP", "Giá nhập", TouchGridColumnAlign.Right, 6, false, 9.5f),
                    MakeCol("GIAVON", "Giá vốn", TouchGridColumnAlign.Right, 7, false, 9.5f),
                    MakeCol("GIATRIVON", "Giá trị vốn", TouchGridColumnAlign.Right, 8, false, 9.5f),
                    MakeCol("GIATRIBAN", "Giá trị bán", TouchGridColumnAlign.Right, 9, false, 9.5f)
                }
            };
        }

        private static TouchGridColumnConfig MakeCol(
            string field, string caption, TouchGridColumnAlign align, int order, bool bold, float fontSize)
        {
            return new TouchGridColumnConfig
            {
                FieldName = field,
                Caption = caption,
                ShortCaption = "",
                Align = align,
                Visible = true,
                Order = order,
                ForeColorArgb = 0,
                Bold = bold,
                Italic = false,
                FontSize = fontSize
            };
        }
    }
}
