using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Dialog Danh mục dùng chung (mở từ nút "Danh mục" của thanh chân <see cref="LookupCombo"/>):
    /// bọc một <see cref="CatalogView"/> Dock=Fill, tiêu đề chữ hoa đúng tên màn danh mục,
    /// cỡ khoảng 90% vùng làm việc của form chủ (tối thiểu 900×560 ở 96 DPI, nhân theo DPI),
    /// có thu nhỏ/phóng to/đóng, co giãn được, nút Thoát ở góc dưới phải và Esc để đóng.
    /// </summary>
    internal sealed class CatalogHostDialog : ThemedDialog
    {
        private const int MinWidth96 = 900;
        private const int MinHeight96 = 560;
        private static readonly CultureInfo ViCulture = AppCulture.Vi;

        private readonly CatalogView _view;
        private readonly Control _contentView;
        private readonly Action<ThemeTokens> _applyContentTheme;
        private readonly FlatButton _btnExit;

        internal CatalogView ViewForTest { get { return _view; } }
        internal Control ContentViewForTest { get { return _contentView; } }
        internal FlatButton ExitButtonForTest { get { return _btnExit; } }

        public CatalogHostDialog(string databasePath, string stableDescId, string title, IWin32Window owner = null)
            : base(FormatTitle(title), "", MinWidth96, MinHeight96)
        {
            if (string.IsNullOrEmpty(databasePath))
                throw new ArgumentException("Chưa có đường dẫn cơ sở dữ liệu.", "databasePath");
            if (string.IsNullOrEmpty(stableDescId))
                throw new ArgumentException("Chưa có mã định nghĩa danh mục (STABLEDESCID).", "stableDescId");

            AllowResize = true;
            MaximizeBox = true;
            MinimizeBox = true;

            ApplySizingForOwner(owner);

            float s = Dpi;
            Body.Padding = new Padding((int)Math.Round(6 * s));
            _view = new CatalogView(databasePath, stableDescId, string.IsNullOrWhiteSpace(title) ? "Danh mục" : title.Trim())
            {
                Dock = DockStyle.Fill
            };
            _contentView = _view;
            Body.Controls.Add(_view);
            _view.BringToFront();

            _btnExit = AddButton("Đóng", null, delegate
            {
                DialogResult = DialogResult.Cancel;
                Close();
            });
            CancelButton = _btnExit;

            ApplyDialogTheme();
        }

        public CatalogHostDialog(
            Control contentView,
            string title,
            Action<ThemeTokens> applyContentTheme = null,
            IWin32Window owner = null,
            string subtitle = "",
            Size? preferredSize96 = null,
            Size? minSize96 = null)
            : base(
                FormatTitle(title),
                subtitle ?? "",
                preferredSize96.HasValue ? preferredSize96.Value.Width : MinWidth96,
                preferredSize96.HasValue ? preferredSize96.Value.Height : MinHeight96)
        {
            if (contentView == null)
                throw new ArgumentNullException("contentView");

            AllowResize = true;
            MaximizeBox = true;
            MinimizeBox = true;

            ApplySizingForOwner(owner, preferredSize96, minSize96);

            float s = Dpi;
            Body.Padding = new Padding((int)Math.Round(6 * s));
            contentView.Dock = DockStyle.Fill;
            _contentView = contentView;
            _applyContentTheme = applyContentTheme;
            Body.Controls.Add(contentView);
            contentView.BringToFront();

            _btnExit = AddButton("Đóng", null, delegate
            {
                DialogResult = DialogResult.Cancel;
                Close();
            });
            CancelButton = _btnExit;

            ApplyDialogTheme();
        }

        /// <summary>
        /// Tìm STABLEDESCID theo tên bảng bằng <see cref="CatalogRepository.FindIdByTable"/> (cùng cách ScreenFactory)
        /// và mở dialog danh mục dạng modal.
        /// </summary>
        public static void ShowForTable(IWin32Window owner, string databasePath, string tableName, string title)
        {
            if (string.IsNullOrEmpty(databasePath) || string.IsNullOrEmpty(tableName))
                return;
            string stableId;
            try
            {
                stableId = new CatalogRepository(databasePath).FindIdByTable(tableName);
            }
            catch (Exception ex)
            {
                Msg.Error(owner, "Không mở được danh mục: " + UserError.Text(ex));
                return;
            }
            if (string.IsNullOrEmpty(stableId))
            {
                Msg.Error(owner, "Không tìm thấy màn danh mục cho bảng " + tableName + ".");
                return;
            }
            using (var dlg = new CatalogHostDialog(databasePath, stableId, title, owner))
                dlg.ShowDialog(owner);
        }

        /// <summary>
        /// Mở màn danh mục tùy biến không đi qua <see cref="CatalogView"/> (ví dụ <see cref="BookingListView"/> cho Phương thức đặt phòng).
        /// </summary>
        public static void ShowForControl(
            IWin32Window owner,
            Func<Control> createView,
            string title,
            Action<Control, ThemeTokens> applyTheme = null,
            string subtitle = "",
            Size? preferredSize96 = null,
            Size? minSize96 = null)
        {
            if (createView == null)
                return;
            Control view;
            try
            {
                view = createView();
            }
            catch (Exception ex)
            {
                Msg.Error(owner, "Không mở được danh mục: " + UserError.Text(ex));
                return;
            }
            if (view == null)
                return;
            Action<ThemeTokens> themeAction = applyTheme == null
                ? (Action<ThemeTokens>)null
                : delegate(ThemeTokens t) { applyTheme(view, t); };
            using (var dlg = new CatalogHostDialog(view, title, themeAction, owner, subtitle, preferredSize96, minSize96))
                dlg.ShowDialog(owner);
        }

        private static string FormatTitle(string title)
        {
            string clean = string.IsNullOrWhiteSpace(title) ? "Danh mục" : title.Trim();
            return clean.ToUpper(ViCulture);
        }

        private void ApplySizingForOwner(IWin32Window owner, Size? preferredSize96 = null, Size? minSize96 = null)
        {
            float s = Dpi;
            int baseMinW = minSize96.HasValue ? minSize96.Value.Width : MinWidth96;
            int baseMinH = minSize96.HasValue ? minSize96.Value.Height : MinHeight96;
            int minW = (int)Math.Ceiling(baseMinW * s);
            int minH = (int)Math.Ceiling(baseMinH * s);

            Rectangle wa = ResolveWorkingArea(owner);
            int targetW;
            int targetH;
            if (preferredSize96.HasValue)
            {
                targetW = Math.Max(minW, (int)Math.Ceiling(preferredSize96.Value.Width * s));
                targetH = Math.Max(minH, (int)Math.Ceiling(preferredSize96.Value.Height * s));
            }
            else
            {
                targetW = Math.Max(minW, (int)Math.Round(wa.Width * 0.90));
                targetH = Math.Max(minH, (int)Math.Round(wa.Height * 0.90));
            }
            if (wa.Width > 0)
                targetW = Math.Min(targetW, wa.Width);
            if (wa.Height > 0)
                targetH = Math.Min(targetH, wa.Height);

            MinimumSize = new Size(
                wa.Width > 0 ? Math.Min(minW, wa.Width) : minW,
                wa.Height > 0 ? Math.Min(minH, wa.Height) : minH);
            Size = new Size(Math.Max(MinimumSize.Width, targetW), Math.Max(MinimumSize.Height, targetH));
        }

        private static Rectangle ResolveWorkingArea(IWin32Window owner)
        {
            var ctl = owner as Control;
            if (ctl != null && !ctl.IsDisposed)
                return Screen.FromControl(ctl).WorkingArea;
            if (owner != null && owner.Handle != IntPtr.Zero)
                return Screen.FromHandle(owner.Handle).WorkingArea;
            return Screen.PrimaryScreen.WorkingArea;
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            if (_view != null && !_view.IsDisposed)
                _view.ApplyTheme(ThemeManager.Current, ThemeManager.Current.Background);
            else if (_applyContentTheme != null && _contentView != null && !_contentView.IsDisposed)
                _applyContentTheme(ThemeManager.Current);
        }

        // Màn có dữ liệu chưa lưu (Tồn kho / Công nợ ban đầu) hỏi trước khi đóng hộp, như khi đóng tab.
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            var guard = _contentView as IConfirmCloseView;
            if (!e.Cancel && guard != null && e.CloseReason == CloseReason.UserClosing && !guard.ConfirmClose())
                e.Cancel = true;
            base.OnFormClosing(e);
        }
    }
}
