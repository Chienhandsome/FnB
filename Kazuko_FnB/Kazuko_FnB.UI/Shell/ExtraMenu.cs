using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Mục ngoài app gốc (docs/specs/appfood-hddt-tu-xa.md): nút "AppFood", "HĐĐT", "Từ xa" trước "Nhân sự" và thẻ
    /// "Hóa đơn điện tử" ở Truy cập nhanh. HĐĐT có 2 mục (docs/specs/hoa-don-dien-tu/giao-dien.md §1):
    /// "Danh sách hóa đơn điện tử" và "Cấu hình kết nối" (chỉ admin). AppFood, Từ xa vẫn mở tab "sẽ được bổ sung".
    /// </summary>
    internal static class ExtraMenu
    {
        public static void Add(MenuModel model, bool isAdmin)
        {
            var invoice = new MenuNode { Id = "ext.einvoice", Title = "HĐĐT", RawName = "HĐĐT" };
            var group = new QuickGroup { Title = "Hóa đơn điện tử", Glyph = GlyphMap.ForGroup("Hóa đơn điện tử"), Columns = 2 };
            var items = new List<MenuNode> { Leaf(EInvoiceUi.ListMenuId, EInvoiceUi.ListTitle) };
            if (isAdmin)
                items.Add(Leaf(EInvoiceUi.ConfigMenuId, EInvoiceUi.ConfigTitle));
            foreach (MenuNode item in items)
            {
                invoice.Children.Add(item);
                group.Items.Add(item);
            }

            int at = IndexBefore(model);
            if (FeatureMap.AllowsMenu(AppFoodUi.MenuId))
                model.Roots.Insert(at++, Leaf(AppFoodUi.MenuId, AppFoodUi.Title));
            if (FeatureMap.AllowsMenu(invoice.Id))
            {
                model.Roots.Insert(at++, invoice);
                model.QuickGroups.Add(group);
            }
            model.Roots.Insert(at, Leaf(RemoteOrderUi.MenuId, RemoteOrderUi.Title));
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
