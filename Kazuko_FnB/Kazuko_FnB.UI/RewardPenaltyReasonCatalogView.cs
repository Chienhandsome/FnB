using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Danh mục Lý do thưởng phạt (DLYDOTHUONGPHAT, danh sách phẳng không ảnh), mở trong <see cref="CatalogHostDialog"/> cỡ gọn
    /// từ nút "Danh mục" cạnh ô Lý do của phiếu Thưởng phạt (docs/specs/danh-muc-ly-do-thuong-phat/).
    /// Quyền theo chức năng Thưởng phạt (Q2); có hộp sửa, thùng rác, giá trị mặc định (chỉ lưu) và lưu vết.
    /// </summary>
    internal sealed class RewardPenaltyReasonCatalogView : SimpleCatalogView
    {
        public const string CatalogTitle = "Lý do thưởng phạt";
        public const string CatalogSubtitle = "Cho phép bạn quản lý và chỉnh sửa danh mục lý do thưởng phạt";

        private readonly RewardPenaltyReasonRepository _repo;

        internal Func<RewardPenaltyReasonEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }

        public RewardPenaltyReasonCatalogView(UserSession session)
            : base(session)
        {
            _repo = new RewardPenaltyReasonRepository(Session.DatabasePath);
            InitializeCatalog();
        }

        protected override string CatalogKindName { get { return CatalogTitle; } }
        protected override string NameColumnHeader { get { return "Tên lý do thưởng phạt"; } }
        protected override bool CanView { get { return AppSession.Can(Session, RewardPenaltyText.FunctionName, RoleModes.View); } }
        protected override bool CanAdd { get { return AppSession.Can(Session, RewardPenaltyText.FunctionName, RoleModes.Add); } }
        protected override bool CanEdit { get { return AppSession.Can(Session, RewardPenaltyText.FunctionName, RoleModes.Edit); } }
        protected override bool CanRemove { get { return AppSession.Can(Session, RewardPenaltyText.FunctionName, RoleModes.Remove); } }
        protected override bool SupportsReadOnlyOpen { get { return false; } }

        private string ActorId
        {
            get { return Session != null && !string.IsNullOrEmpty(Session.UserId) ? Session.UserId : (AppSession.UserId ?? "admin"); }
        }

        internal static CatalogHostDialog CreateHostDialog(UserSession session, IWin32Window owner = null)
        {
            return CreateHostDialogForView(
                new RewardPenaltyReasonCatalogView(session),
                CatalogTitle,
                CatalogSubtitle,
                owner);
        }

        internal static void ShowCatalogDialog(IWin32Window owner, UserSession session)
        {
            ShowCatalogDialogForView(owner, session, CreateHostDialog, HostDialogOpenerForTest);
        }

        protected override IList<SimpleCatalogItem> LoadActiveRows()
        {
            List<RewardPenaltyReasonRow> rows = _repo.LoadAll();
            var items = new List<SimpleCatalogItem>(rows.Count);
            foreach (RewardPenaltyReasonRow row in rows)
                items.Add(new SimpleCatalogItem { Id = row.Id, Name = row.Name ?? "", ImageId = null });
            return items;
        }

        protected override IList<LookupItem> LoadRecycledRows()
        {
            List<RewardPenaltyReasonRow> rows = _repo.LoadRecycled();
            var items = new List<LookupItem>(rows.Count);
            foreach (RewardPenaltyReasonRow row in rows)
                items.Add(new LookupItem { Id = row.Id, Name = row.Name ?? "" });
            return items;
        }

        protected override string LoadDefaultId()
        {
            return _repo.LoadDefaultId();
        }

        protected override void SaveDefaultId(string id)
        {
            _repo.SaveDefaultId(id);
        }

        protected override void OpenEditDialog(string id, bool readOnly, Action<string> onSaved)
        {
            if (readOnly)
                return;
            RewardPenaltyReasonRow row = null;
            if (!string.IsNullOrEmpty(id))
            {
                try
                {
                    row = _repo.Load(id);
                }
                catch (DataAccessException ex)
                {
                    ShowWarning("Không tải được dữ liệu: " + UserError.Text(ex), true);
                    return;
                }
                if (row == null)
                {
                    ShowWarning(RewardPenaltyReasonRepository.Gone, false);
                    Reload(null);
                    return;
                }
            }
            using (var dlg = new RewardPenaltyReasonEditDialog(Session, row))
            {
                DialogResult res = EditDialogOpenerForTest != null
                    ? EditDialogOpenerForTest(dlg)
                    : dlg.ShowDialog(FindForm());
                if (res == DialogResult.OK && onSaved != null)
                    onSaved(dlg.SavedId);
            }
        }

        protected override string MoveToRecycle(string id)
        {
            return _repo.MoveToRecycle(
                id,
                ActorId,
                deletedName => AuditText.RewardPenaltyReasonRecycledEntries(Session.DatabasePath, Session, id, deletedName));
        }

        protected override string RestoreFromRecycle(string id)
        {
            return _repo.Restore(id, ActorId);
        }

        protected override string DeletePermanently(string id)
        {
            return _repo.Delete(
                id,
                name => AuditText.RewardPenaltyReasonDeletedEntries(Session.DatabasePath, Session, id, name));
        }
    }
}
