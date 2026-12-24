using System;
using System.Drawing;
using System.Windows.Forms;
using FastReport.Preview;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Khung báo cáo cảm ứng (docs/specs/pos-cam-ung/man-dot-1.md §4): cột tham số bên trái, trang in bên phải,
    /// thanh nút to phía trên. Dữ liệu, tham số, mẫu in và quyền là của chính màn báo cáo desktop được nhúng bên trong.
    /// </summary>
    internal sealed partial class TouchReportForm : BaseForm
    {
        private readonly Control _view;
        private readonly IReportParameterView _report;
        private readonly Control _bar;
        private readonly PreviewControl _preview;
        private readonly bool _built;

        private readonly Label _lblTitle = new Label { TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        private readonly Panel _filterPane = new Panel();
        private readonly Panel _previewHost = new Panel();
        private readonly TouchButton _btnFilter = new TouchButton { Text = "LỌC THAM SỐ", IsSelected = true };
        private readonly TouchButton _btnLoad = new TouchButton { Text = "TẢI DỮ LIỆU" };
        private readonly TouchButton _btnPrev = new TouchButton { Text = "◀" };
        private readonly TouchButton _btnNext = new TouchButton { Text = "▶" };
        private readonly TouchButton _btnZoomOut = new TouchButton { Text = "−" };
        private readonly TouchButton _btnZoomIn = new TouchButton { Text = "+" };
        private readonly TouchButton _btnClose = new TouchButton { Text = "THOÁT" };
        private readonly Label _lblPage = new Label { TextAlign = ContentAlignment.MiddleCenter };
        private Control _btnPrint;
        private Control _btnExport;

        private readonly Font _titleFont;
        private readonly Font _btnFont;
        private readonly Font _fieldFont;

        internal TouchButton LoadButtonForTest { get { return _btnLoad; } }

        internal static TouchReportForm CreateForTest(string title, Control view)
        {
            var report = view as IReportParameterView;
            PreviewControl preview = FindPreview(view);
            if (report == null || preview == null)
            {
                if (view != null)
                    view.Dispose();
                return null;
            }
            return new TouchReportForm(title, view, report, preview);
        }

        /// <summary>
        /// Mở khung cảm ứng cho mục báo cáo. Trả false khi mục không phải báo cáo dựng được trang in
        /// (nơi gọi mở tiếp màn desktop như cũ).
        /// </summary>
        public static bool TryShow(IWin32Window owner, MenuNode node, UserSession session)
        {
            if (node == null || !node.IsLeaf || session == null || string.IsNullOrEmpty(session.DatabasePath))
                return false;

            bool isBusiness = ReportMenuConstants.IsBusinessResultReport(node.ReportId)
                || string.Equals(node.Id, BusinessResultView.MenuId, StringComparison.Ordinal);
            bool isDaily = ReportMenuConstants.IsDailyActivityReport(node.ReportId)
                || string.Equals(node.Id, DailyActivityView.MenuId, StringComparison.Ordinal);
            if (!isBusiness && !isDaily && string.IsNullOrEmpty(node.ReportId))
                return false;

            string templateReportId = isBusiness ? PrintConstants.BusinessResultReportId
                : isDaily ? PrintConstants.DailyActivityReportId
                : node.ReportId;
            // Báo cáo tự sinh dựng trang in bằng mã, không cần mẫu trong CSDL.
            bool codeBuilt = !isBusiness && !isDaily && !SqlReportRegistry.IsImplemented(node.ReportId)
                && AutoReportRegistry.IsImplemented(node.ReportId);
            string error;
            if (!codeBuilt && new PrintTemplateRepository(session.DatabasePath).LoadReportTemplate(templateReportId, node.Title, out error) == null)
                return false;

            Control view = string.IsNullOrEmpty(node.ReportId)
                ? ScreenFactory.CreateView(node, session)
                : ScreenFactory.CreateReportView(node, session, true);
            var report = view as IReportParameterView;
            PreviewControl preview = FindPreview(view);
            if (report == null || preview == null || !report.CanShowReport)
            {
                if (view != null)
                    view.Dispose();
                return false;
            }

            using (var form = new TouchReportForm(node.Title, view, report, preview))
                form.ShowDialog(owner);
            return true;
        }

        private TouchReportForm(string title, Control view, IReportParameterView report, PreviewControl preview)
        {
            _view = view;
            _report = report;
            _bar = report.ParameterBar;
            _preview = preview;

            Text = title ?? "Báo cáo";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            DoubleBuffered = true;
            BackColor = TouchPalette.MapBackground;

            _titleFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1f, FontStyle.Bold);
            _fieldFont = TouchPalette.CreateBodyFont(2f, FontStyle.Regular);

            _lblTitle.Text = "  " + (title ?? "").ToUpper();
            foreach (Label label in new[] { _lblTitle, _lblPage })
            {
                label.Font = _titleFont;
                label.BackColor = TouchPalette.PayHeaderBack;
                label.ForeColor = TouchPalette.TextLight;
            }

            BuildParameterColumn();
            BuildToolbar();

            _preview.ToolbarVisible = false;
            _preview.StatusbarVisible = false;
            _preview.UIStyle = FastReport.Utils.UIStyle.Office2007Silver;
            view.Dock = DockStyle.Fill;
            _previewHost.Controls.Add(view);

            Controls.AddRange(new Control[]
            {
                _lblTitle, _filterPane, _previewHost, _btnFilter, _btnPrint, _btnExport,
                _btnPrev, _lblPage, _btnNext, _btnZoomOut, _btnZoomIn, _btnClose
            });
            _built = true;
            PerformLayout();
            Shown += delegate { FitPage(); };
        }

        private static PreviewControl FindPreview(Control root)
        {
            if (root == null)
                return null;
            var preview = root as PreviewControl;
            if (preview != null)
                return preview;
            foreach (Control child in root.Controls)
            {
                preview = FindPreview(child);
                if (preview != null)
                    return preview;
            }
            return null;
        }

        private void BuildToolbar()
        {
            // Nút In, Xuất của màn desktop (nếu có) được chuyển lên thanh này để giữ nguyên cách xử lý.
            if (_btnPrint == null)
                _btnPrint = MakeButton(new TouchButton { Text = "IN" }, delegate { _preview.Print(); });
            else
                _btnPrint.Font = _btnFont;
            if (_btnExport == null)
                _btnExport = MakeButton(new TouchButton { Text = "XUẤT" }, delegate { _preview.Save(); });
            else
                _btnExport.Font = _btnFont;

            MakeButton(_btnFilter, delegate
            {
                _btnFilter.IsSelected = !_btnFilter.IsSelected;
                PerformLayout();
                FitPage();
            });
            MakeButton(_btnPrev, delegate { _preview.Prior(); UpdatePageLabel(); });
            MakeButton(_btnNext, delegate { _preview.Next(); UpdatePageLabel(); });
            MakeButton(_btnZoomOut, delegate { _preview.ZoomOut(); });
            MakeButton(_btnZoomIn, delegate { _preview.ZoomIn(); });
            MakeButton(_btnClose, delegate { Close(); });
        }

        private TouchButton MakeButton(TouchButton button, EventHandler click)
        {
            Color back = button == _btnClose ? TouchPalette.NumpadCancelBack : TouchPalette.NeutralButtonBack;
            button.Font = _btnFont;
            button.FillColor = back;
            button.ForeColor = TouchPalette.ReadableForeColor(back);
            button.Click += click;
            return button;
        }

        /// <summary>
        /// Vùng quanh trang giấy và viền trang theo bảng màu (mặc định của FastReport là nền đen, viền vàng).
        /// Mỗi lần tải dữ liệu FastReport tạo vùng xem mới nên phải gọi lại.
        /// </summary>
        private void ApplyPreviewTheme()
        {
            Color back = TouchPalette.MapBackground;
            _preview.PageBorderColor = TouchPalette.TableTileBorder;
            _preview.ActivePageBorderColor = TouchPalette.TableTileBorder;
            PaintWorkspaces(_preview, back);
        }

        // Thư viện không mở thuộc tính màu nền vùng xem, chỉ có 4 trường protected (chuyển sắc trên, dưới).
        // Không thấy trường (đổi bản thư viện) thì giữ nền xám nhạt của kiểu Office2007Silver.
        private static readonly System.Reflection.FieldInfo[] WorkspaceColorFields =
        {
            WorkspaceColorField("FColor1"), WorkspaceColorField("FColor2"),
            WorkspaceColorField("FColor3"), WorkspaceColorField("FColor4")
        };

        private static System.Reflection.FieldInfo WorkspaceColorField(string name)
        {
            return typeof(DevComponents.DotNetBar.PanelX).GetField(
                name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        }

        // Nền đã vẽ được thư viện giữ lại thành ảnh; phải bỏ ảnh đó thì màu mới mới hiện.
        private static readonly System.Reflection.MethodInfo WorkspaceCacheReset =
            typeof(DevComponents.DotNetBar.PanelX).GetMethod("DisposeThemeCachedBitmap",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        private static void PaintWorkspaces(Control root, Color back)
        {
            foreach (Control child in root.Controls)
            {
                if (child is DevComponents.DotNetBar.PanelX)
                {
                    foreach (System.Reflection.FieldInfo field in WorkspaceColorFields)
                    {
                        if (field != null)
                            field.SetValue(child, back);
                    }
                    if (WorkspaceCacheReset != null)
                        WorkspaceCacheReset.Invoke(child, null);
                    child.Invalidate();
                }
                PaintWorkspaces(child, back);
            }
        }

        private void FitPage()
        {
            ApplyPreviewTheme();
            _preview.ZoomPageWidth();
            UpdatePageLabel();
        }

        private void UpdatePageLabel()
        {
            _lblPage.Text = _preview.PageCount > 0 ? _preview.PageNo + " / " + _preview.PageCount : "-";
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (!_built)
                return;
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            int pad = Math.Max(4, (int)(6 * s));
            int titleH = Math.Max(36, (int)(42 * s));
            int toolH = Math.Max(48, (int)(54 * s));
            int paneW = _btnFilter.IsSelected ? Math.Max((int)(260 * s), w * 24 / 100) : 0;

            _lblTitle.SetBounds(pad, pad, w - pad * 2, titleH);
            int y = pad * 2 + titleH;

            var items = new Control[]
            {
                _btnFilter, _btnPrint, _btnExport, _btnPrev, _lblPage, _btnNext, _btnZoomOut, _btnZoomIn, _btnClose
            };
            float[] weights = { 1.8f, 1f, 1.4f, 0.8f, 1f, 0.8f, 0.8f, 0.8f, 1.2f };
            float total = 0f;
            foreach (float weight in weights)
                total += weight;
            int usable = w - pad * (items.Length + 1);
            int x = pad;
            for (int i = 0; i < items.Length; i++)
            {
                int width = (int)(usable * weights[i] / total);
                items[i].SetBounds(x, y, width, toolH);
                x += width + pad;
            }
            y += toolH + pad;

            int bodyH = h - y - pad;
            _filterPane.Visible = paneW > 0;
            _filterPane.SetBounds(pad, y, paneW, bodyH);
            int previewX = paneW > 0 ? pad * 2 + paneW : pad;
            _previewHost.SetBounds(previewX, y, w - previewX - pad, bodyH);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeParameterColumn();
                _view.Dispose();
            }
            base.Dispose(disposing);
            if (disposing)
            {
                _titleFont.Dispose();
                _btnFont.Dispose();
                _fieldFont.Dispose();
            }
        }
    }
}
