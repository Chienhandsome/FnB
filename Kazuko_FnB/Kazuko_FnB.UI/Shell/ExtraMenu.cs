using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Mục ngoài app gốc (docs/specs/appfood-hddt-tu-xa.md): nút "AppFood", "HĐĐT", "Từ xa" trước "Nhân sự" và thẻ
    /// "Hóa đơn điện tử" ở Truy cập nhanh. Mới có giao diện: bấm vào mở tab "sẽ được bổ sung".
    /// </summary>
    internal static class ExtraMenu
    {
        private static readonly string[][] Providers =
        {
            new[] { "viettel", "Viettel" },
            new[] { "vnpt", "VNPT" },
            new[] { "misa", "MISA" },
            new[] { "bkav", "BKAV" },
            new[] { "fpt", "FPT" },
            new[] { "easyinvoice", "EasyInvoice" }
        };

        public static void Add(MenuModel model)
        {
            var invoice = new MenuNode { Id = "ext.einvoice", Title = "HĐĐT", RawName = "HĐĐT" };
            var group = new QuickGroup { Title = "Hóa đơn điện tử", Glyph = GlyphMap.ForGroup("Hóa đơn điện tử"), Columns = 2 };
            foreach (string[] p in Providers)
            {
                MenuNode item = Leaf("ext.einvoice." + p[0], p[1]);
                invoice.Children.Add(item);
                group.Items.Add(item);
            }

            int at = IndexBefore(model);
            model.Roots.Insert(at, Leaf("ext.appfood", "AppFood"));
            model.Roots.Insert(at + 1, invoice);
            model.Roots.Insert(at + 2, Leaf("ext.remote", "Từ xa"));
            model.QuickGroups.Add(group);
        }

        /// <summary>Trước "Nhân sự"; người không thấy nhóm đó thì đặt trước "Báo cáo" / "Trợ giúp".</summary>
        private static int IndexBefore(MenuModel model)
        {
            int at = model.Roots.FindIndex(r => r.Title == "Nhân sự");
            if (at < 0)
                at = model.Roots.FindIndex(r => r.Id == "rpt" || r.Id == "help");
            return at < 0 ? model.Roots.Count : at;
        }

        private static MenuNode Leaf(string id, string title)
        {
            return new MenuNode { Id = id, Title = title, RawName = title, Action = MenuAction.OpenTab };
        }
    }
}
