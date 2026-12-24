using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    // Khung "Tham số báo cáo" và khung "Các bước xem báo cáo" (docs/specs/tab-bao-cao/nghiep-vu.md §5–§6).
    internal sealed partial class ReportBrowserView
    {
        private readonly Panel _paramPane = new Panel { Dock = DockStyle.Fill };
        private readonly Panel _paramHeader = new Panel { Dock = DockStyle.Top };
        private readonly Label _paramTitle = new Label { Dock = DockStyle.Top, AutoSize = false, Text = "Tham số báo cáo", TextAlign = ContentAlignment.MiddleLeft };
        private readonly Label _reportName = new Label { Dock = DockStyle.Fill, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        private readonly Panel _paramHost = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        private readonly Label _paramMessage = new Label { Dock = DockStyle.Fill, AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Tag = "muted", Visible = false };
        private readonly Panel _paramFooter = new Panel { Dock = DockStyle.Top };
        private readonly FlatButton _btnShow = new FlatButton { Text = "Hiển thị", Tag = "primary" };
        private readonly Panel _helpPane = new Panel { Dock = DockStyle.Right, Tag = "surface" };
        private readonly Label _helpText = new Label { Dock = DockStyle.Fill, AutoSize = false };

        private MenuNode _currentReport;
        private Control _paramView;

        internal MenuNode CurrentReportForTest { get { return _currentReport; } }
        internal Control ParameterViewForTest { get { return _paramView; } }
        internal FlatButton ShowButtonForTest { get { return _btnShow; } }
        internal string ParameterMessageForTest { get { return _paramMessage.Visible ? _paramMessage.Text : null; } }

        /// <summary>Selftest: bấm Hiển thị mà không bật hộp báo.</summary>
        internal bool SuppressMessageForTest { get; set; }
        internal string LastWarningForTest { get; private set; }

        private void BuildParameterPane()
        {
            float s = _s;
            _paramTitle.Font = _boldFont;
            _paramTitle.Height = (int)(30 * s);
            _reportName.Font = _boldFont;
            _paramHeader.Height = (int)(62 * s);
            _paramHeader.Padding = new Padding((int)(12 * s), (int)(4 * s), (int)(12 * s), 0);
            _paramHeader.Controls.Add(_reportName);
            _paramHeader.Controls.Add(_paramTitle);
            _paramHeader.Paint += delegate (object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(Draw.StrongBorder(ThemeManager.Current)))
                    e.Graphics.DrawLine(pen, 0, _paramHeader.Height - 1, _paramHeader.Width, _paramHeader.Height - 1);
            };

            // Thứ tự dock trong _paramHost: dải tham số (thêm sau cùng) ở trên, nút Hiển thị ngay dưới, chữ báo lấp phần còn lại.
            _paramMessage.Font = _bodyFont;
            _paramHost.Controls.Add(_paramMessage);

            _btnShow.Font = _bodyFont;
            _btnShow.Size = new Size(Math.Max((int)(160 * s), TextRenderer.MeasureText(_btnShow.Text, _bodyFont).Width + (int)(40 * s)), (int)(40 * s));
            _paramFooter.Height = (int)(56 * s);
            _paramFooter.Controls.Add(_btnShow);
            _paramFooter.Resize += delegate
            {
                _btnShow.Location = new Point((int)(12 * s), (_paramFooter.Height - _btnShow.Height) / 2);
            };
            _btnShow.Click += delegate { ShowCurrentReport(); };

            _paramPane.Padding = new Padding((int)(6 * s), (int)(6 * s), (int)(6 * s), (int)(6 * s));
            _paramHost.Controls.Add(_paramFooter);
            _paramPane.Controls.Add(_paramHost);
            _paramPane.Controls.Add(_paramHeader);
        }

        private void BuildHelpPane()
        {
            float s = _s;
            var title = new Label
            {
                Dock = DockStyle.Top,
                AutoSize = false,
                Height = (int)(30 * s),
                Text = "Các bước xem báo cáo",
                Font = _boldFont,
                TextAlign = ContentAlignment.MiddleLeft
            };
            _helpText.Font = _bodyFont;
            _helpText.Text =
                "1. Chọn báo cáo ở cột trái: mở nhóm để thấy báo cáo (Tất cả), chọn nhanh (Thường dùng) hoặc gõ tên (Tìm kiếm)." + Environment.NewLine + Environment.NewLine +
                "2. Nhập tham số: khoảng ngày (mũi tên cạnh ô ngày có các mốc chọn nhanh), các ô lọc và mẫu in." + Environment.NewLine + Environment.NewLine +
                "3. Bấm Hiển thị để mở báo cáo trong tab mới. Nháy đúp tên báo cáo để mở ngay với tham số mặc định." + Environment.NewLine + Environment.NewLine +
                "4. Trong tab báo cáo: đổi lọc rồi bấm Tải dữ liệu (F5); dùng Xem trước, In hoặc Xuất Excel.";
            _helpPane.Padding = new Padding((int)(14 * s), (int)(10 * s), (int)(14 * s), (int)(10 * s));
            _helpPane.Controls.Add(_helpText);
            _helpPane.Controls.Add(title);
        }

        /// <summary>Nạp khung tham số cho báo cáo (null = chưa chọn). Báo cáo trước bị bỏ tham số đang nhập.</summary>
        private void LoadParameters(MenuNode report)
        {
            if (report != null && ReferenceEquals(report, _currentReport))
                return;
            DisposeParameterView();
            _currentReport = report;
            _tree.Current = report;
            _reportName.Text = report == null ? "" : report.Title;
            _btnShow.Enabled = report != null;

            if (report == null)
            {
                ShowParameterMessage("Chưa chọn báo cáo");
                return;
            }

            Control view;
            try
            {
                Cursor = Cursors.WaitCursor;
                view = Dialogs.ScreenFactory.CreateReportView(report, _session, false);
            }
            catch (Exception ex)
            {
                ShowParameterMessage("Không nạp được tham số báo cáo: " + UserError.Text(ex));
                _btnShow.Enabled = false;
                return;
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            var pv = view as IReportParameterView;
            if (pv == null)
            {
                // Báo cáo chưa làm: không có ô; Hiển thị vẫn mở tab báo "chưa làm".
                view.Dispose();
                ShowParameterMessage(ReportMenuConstants.NotImplementedMessage);
                return;
            }
            if (!pv.CanShowReport)
            {
                view.Dispose();
                ShowParameterMessage("Không có quyền xem báo cáo này");
                _btnShow.Enabled = false;
                return;
            }

            pv.ShowParametersOnly();
            _paramMessage.Visible = false;
            view.Dock = DockStyle.Top;
            _paramView = view;
            _paramHost.Controls.Add(view);
            Control bar = pv.ParameterBar;
            bar.SizeChanged += delegate { FitParameterView(view, bar); };
            view.VisibleChanged += delegate { FitParameterView(view, bar); };
            FitParameterView(view, bar);
        }

        /// <summary>Dải tham số cao vừa các ô (tự xuống dòng theo bề ngang) để nút Hiển thị nằm ngay dưới.</summary>
        private static void FitParameterView(Control view, Control bar)
        {
            // Visible của control con chỉ đúng khi màn đang hiện; dải tham số luôn tính.
            int h = bar.Height;
            foreach (Control c in view.Controls)
                if (c != bar && c.Visible && c.Dock == DockStyle.Top)
                    h += c.Height;
            if (h > 0 && view.Height != h)
                view.Height = h;
        }

        private void ShowParameterMessage(string text)
        {
            _paramMessage.Text = text;
            _paramMessage.Visible = true;
            _paramMessage.BringToFront();
        }

        private void DisposeParameterView()
        {
            Control old = _paramView;
            _paramView = null;
            if (old == null)
                return;
            _paramHost.Controls.Remove(old);
            old.Dispose();
        }

        /// <summary>Hiển thị: mở tab kết quả với đúng tham số đang có trong khung (nghiep-vu.md §6).</summary>
        private void ShowCurrentReport()
        {
            MenuNode report = _currentReport;
            if (report == null || _open == null)
                return;
            ReportParameterSnapshot snap = null;
            var pv = _paramView as IReportParameterView;
            if (pv != null)
            {
                snap = ReportParameterSnapshot.Capture(pv.ParameterBar);
                string err;
                if (!snap.TryValidateDateOrder(out err))
                {
                    LastWarningForTest = err;
                    if (!SuppressMessageForTest)
                        Msg.Warning(this, err);
                    return;
                }
            }
            LastWarningForTest = null;
            // Báo cáo chưa làm: không có tham số, mở như nháy đúp.
            _open(report, snap);
        }

        private void ApplyPaneTheme(ThemeTokens t)
        {
            ThemeApplier.Apply(_paramHeader, t);
            ThemeApplier.Apply(_paramFooter, t);
            _paramFooter.BackColor = t.Background;
            ThemeApplier.Apply(_helpPane, t);
            _paramPane.BackColor = t.Background;
            _paramHost.BackColor = t.Background;
            _paramMessage.BackColor = Color.Transparent;
            _paramMessage.ForeColor = t.TextMuted;
            _paramHeader.Invalidate();
        }
    }
}
