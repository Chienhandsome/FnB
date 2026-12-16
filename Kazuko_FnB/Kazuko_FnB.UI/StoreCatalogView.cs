using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Danh mục Cửa hàng (DCUAHANG, danh sách phẳng ảnh + tên), mở trong <see cref="CatalogHostDialog"/> cỡ gọn từ menu
    /// HOẠT ĐỘNG &gt; Danh mục cửa hàng và nút "Danh mục" cạnh ô chọn Cửa hàng (docs/specs/danh-muc-hop-thoai/index.md Đợt 2).
    /// Dùng lại toàn bộ luật, quyền, thùng rác, lưu vết và nạp lại cửa hàng phiên của <see cref="StoreService"/>.
    /// </summary>
    internal sealed class StoreCatalogView : SimpleCatalogView
    {
        private readonly StoreService _service;

        internal Func<StoreEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }

        public StoreCatalogView(UserSession session)
            : base(session)
        {
            _service = new StoreService(Session);
            InitializeCatalog();
        }

        protected override string CatalogKindName { get { return StoreText.Kind; } }
        protected override string NameColumnHeader { get { return "Tên cửa hàng"; } }
        protected override bool CanView { get { return _service.CanView; } }
        protected override bool CanAdd { get { return _service.CanAdd; } }
        protected override bool CanEdit { get { return _service.CanEdit; } }
        protected override bool CanRemove { get { return _service.CanRemove; } }

        internal static CatalogHostDialog CreateHostDialog(UserSession session, IWin32Window owner = null)
        {
            return CreateHostDialogForView(
                new StoreCatalogView(session),
                StoreText.CatalogTitle,
                StoreText.CatalogSubtitle,
                owner);
        }

        internal static void ShowCatalogDialog(IWin32Window owner, UserSession session)
        {
            ShowCatalogDialogForView(owner, session, CreateHostDialog, HostDialogOpenerForTest);
        }

        protected override IList<SimpleCatalogItem> LoadActiveRows()
        {
            List<StoreRow> rows = _service.LoadAll();
            var items = new List<SimpleCatalogItem>(rows.Count);
            foreach (StoreRow row in rows)
                items.Add(new SimpleCatalogItem { Id = row.Id, Name = row.Name ?? "", ImageId = row.ImageId });
            return items;
        }

        protected override IList<LookupItem> LoadRecycledRows()
        {
            List<StoreRow> rows = _service.LoadRecycled();
            var items = new List<LookupItem>(rows.Count);
            foreach (StoreRow row in rows)
                items.Add(new LookupItem { Id = row.Id, Name = row.Name ?? "" });
            return items;
        }

        protected override string LoadDefaultId()
        {
            return _service.LoadDefaultId();
        }

        protected override void SaveDefaultId(string id)
        {
            _service.SaveDefaultId(id);
        }

        protected override void OpenEditDialog(string id, bool readOnly, Action<string> onSaved)
        {
            using (var dlg = new StoreEditDialog(Session, id, readOnly))
            {
                if (!readOnly && onSaved != null)
                    dlg.Saved += delegate { onSaved(dlg.SavedId); };
                if (EditDialogOpenerForTest != null)
                    EditDialogOpenerForTest(dlg);
                else
                    dlg.ShowDialog(FindForm());
            }
        }

        protected override string MoveToRecycle(string id)
        {
            StoreDeleteResult res = _service.MoveToRecycle(id);
            return res.Ok ? null : (res.ErrorMessage ?? "Không xóa được dữ liệu.");
        }

        protected override string RestoreFromRecycle(string id)
        {
            StoreDeleteResult res = _service.Restore(id);
            return res.Ok ? null : (res.ErrorMessage ?? "Không khôi phục được dữ liệu.");
        }

        protected override string DeletePermanently(string id)
        {
            StoreDeleteResult res = _service.Delete(id);
            return res.Ok ? null : (res.ErrorMessage ?? "Không xóa được dữ liệu.");
        }
    }
}
