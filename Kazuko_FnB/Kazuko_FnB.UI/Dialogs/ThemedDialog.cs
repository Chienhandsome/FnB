using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Data;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Nền chung cho các hộp thoại (spec style-v8 V2): cửa sổ không viền + thanh tiêu đề tự vẽ màu theme,
    /// dải mô tả nền trắng (tự ẩn khi rỗng), thân nền trắng, chân chứa nút (căn phải) và dòng phím tắt (nếu tách được).
    /// Tự tô lại khi đổi theme (xem thử/áp dụng). Kích thước truyền theo 96 DPI, tự nhân theo DeviceDpi.
    /// </summary>
    internal partial class ThemedDialog : BaseForm
    {
        private readonly TitleHeaderPanel _header = new TitleHeaderPanel();
        private readonly SubtitleStripPanel _subtitleBar = new SubtitleStripPanel();
        private readonly Panel _body = new Panel { Dock = DockStyle.Fill };
        private readonly Panel _footer = new Panel { Dock = DockStyle.Bottom, Tag = "footer" };
        private readonly FlowLayoutPanel _buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Tag = "footer"
        };
        // UseMnemonic = false để dấu & trong phím tắt hiện đúng chữ (không bị nuốt làm phím tắt menu).
        private readonly Label _shortcutLabel = new Label
        {
            Dock = DockStyle.Bottom,
            AutoSize = false,
            Tag = "muted",
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Visible = false
        };
        private readonly Font _shortcutFont;
        private readonly int _baseFooterHeight;
        private readonly int _shortcutHeight;
        private bool _allowResize;
        private bool _subtitleShown;
        private bool _shortcutVisible;
        private string _rawSubtitle = "";
        private string _subtitleDisplay = "";
        private string _shortcutText = "";

        /// <summary>
        /// Bắn sau mỗi lần lưu thành công khi hộp thoại vẫn mở (nút "Lưu"), để màn hình gốc làm mới ngay
        /// thay vì đợi đóng hộp thoại. Lớp con gọi <see cref="RaiseSaved"/> khi đã ghi DB xong.
        /// </summary>
        public event EventHandler Saved;

        protected void RaiseSaved()
        {
            EventHandler h = Saved;
            if (h != null)
                h(this, EventArgs.Empty);
        }

        public ThemedDialog(string title, string subtitle, int widthAt96, int heightAt96)
        {
            float s = DeviceDpi / 96f;
            // Font, icon, AutoScaleMode.None và đăng ký ThemeChanged do BaseForm lo.
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            KeyPreview = true;
            DoubleBuffered = true;
            ResizeRedraw = true;
            Padding = new Padding(1);
            Text = title;
            ClientSize = new Size((int)(widthAt96 * s), (int)(heightAt96 * s));

            _header.Height = (int)Math.Round(40 * s);
            _header.TitleText = ToUpperVi(title);

            _subtitleBar.Height = (int)Math.Round(34 * s);

            _baseFooterHeight = (int)Math.Round(56 * s);
            _shortcutHeight = (int)Math.Round(20 * s);
            _footer.Height = _baseFooterHeight;
            _buttons.Padding = new Padding((int)(12 * s), (int)(8 * s), (int)(12 * s), (int)(8 * s));
            _shortcutFont = AppFonts.Light(9f);
            _shortcutLabel.Font = _shortcutFont;
            _shortcutLabel.Height = _shortcutHeight;
            _shortcutLabel.Padding = new Padding((int)(12 * s), 0, (int)(12 * s), 0);
            _footer.Controls.Add(_buttons);
            _footer.Controls.Add(_shortcutLabel);

            _body.Padding = new Padding((int)(12 * s));

            // Thứ tự thêm quyết định thứ tự dock: thân (index 0) → chân → dải mô tả → thanh tiêu đề.
            Controls.Add(_body);
            Controls.Add(_footer);
            Controls.Add(_subtitleBar);
            Controls.Add(_header);

            ApplySubtitle(subtitle);
            UpdateMaximizedBounds();

            Load += delegate { ApplyDialogTheme(); };
        }

        /// <summary>Cho phép kéo 4 cạnh/góc để đổi kích thước hộp thoại không viền (thay FormBorderStyle.Sizable).</summary>
        protected internal bool AllowResize
        {
            get { return _allowResize; }
            set
            {
                if (_allowResize == value)
                    return;
                _allowResize = value;
                UpdateChromePadding();
            }
        }

        /// <summary>Icon 24px bên trái dòng mô tả; ảnh dùng chung từ IconCatalog (không Dispose).</summary>
        protected Image HeaderIcon
        {
            get { return _subtitleBar.IconImage; }
            set { _subtitleBar.IconImage = value; }
        }

        /// <summary>Thanh chân hộp thoại (chứa các nút); lớp con có thể thêm control dock bên trái (vd. dòng thông báo).</summary>
        protected Panel FooterPanel
        {
            get { return _footer; }
        }

        /// <summary>Vùng nội dung (Padding 12px); thêm control con vào đây.</summary>
        protected Panel Body
        {
            get { return _body; }
        }

        /// <summary>Tổng chiều cao khung quanh Body (tiêu đề + dải mô tả nếu hiện + chân + viền 1px trên/dưới).</summary>
        protected int ChromeHeight
        {
            // Dùng cờ riêng: Visible của control con luôn false khi form chưa hiện, làm thiếu chiều cao dải mô tả.
            get { return _header.Height + (_subtitleShown ? _subtitleBar.Height : 0) + _footer.Height + Padding.Vertical; }
        }

        // Hook kiểm thử (selftest).
        internal Panel BodyForTest { get { return _body; } }
        internal Panel FooterForTest { get { return _footer; } }
        internal bool SubtitleBarVisibleForTest { get { return _subtitleBar.Visible; } }
        internal string SubtitleDisplayForTest { get { return _subtitleDisplay; } }
        internal bool ShortcutBarVisibleForTest { get { return _shortcutLabel.Visible; } }
        internal string ShortcutTextForTest { get { return _shortcutText; } }
        internal string HeaderDisplayTitleForTest { get { return _header.TitleText; } }
        internal Image HeaderIconForTest { get { return HeaderIcon; } }

        /// <summary>Đổi tiêu đề (Form.Text giữ nguyên chữ gốc; thanh tiêu đề tự vẽ viết hoa theo vi-VN).</summary>
        protected void SetTitle(string title)
        {
            Text = title;
            _header.TitleText = ToUpperVi(title);
        }

        protected string SubtitleText
        {
            get { return _rawSubtitle; }
            set { ApplySubtitle(value); }
        }

        private void ApplySubtitle(string raw)
        {
            _rawSubtitle = raw ?? "";
            SplitSubtitleAndShortcuts(_rawSubtitle, out _subtitleDisplay, out _shortcutText);
            _subtitleBar.SubtitleText = _subtitleDisplay;
            _subtitleShown = !string.IsNullOrWhiteSpace(_subtitleDisplay);
            _subtitleBar.Visible = _subtitleShown;

            bool showShortcut = !string.IsNullOrWhiteSpace(_shortcutText);
            _shortcutLabel.Text = _shortcutText;
            _shortcutLabel.Visible = showShortcut;
            if (showShortcut != _shortcutVisible)
            {
                _shortcutVisible = showShortcut;
                _footer.Height += showShortcut ? _shortcutHeight : -_shortcutHeight;
            }
        }

        /// <summary>
        /// Tách cụm phím tắt trong ngoặc tròn (chứa "Ctrl", "ESC", "Esc" hoặc "F" kèm chữ số) cuối cùng khỏi dòng mô tả.
        /// Phần mô tả còn lại được bỏ khoảng trắng thừa và dấu chấm đứng một mình ở cuối.
        /// </summary>
        internal static void SplitSubtitleAndShortcuts(string raw, out string subtitle, out string shortcuts)
        {
            string src = raw ?? "";
            int lastStart = -1;
            int lastEnd = -1;
            int idx = 0;
            while (idx < src.Length)
            {
                int open = src.IndexOf('(', idx);
                if (open < 0)
                    break;
                int close = src.IndexOf(')', open + 1);
                if (close < 0)
                    break;
                int innerOpen = src.IndexOf('(', open + 1);
                if (innerOpen >= 0 && innerOpen < close)
                {
                    idx = innerOpen;
                    continue;
                }
                string segment = src.Substring(open, close - open + 1);
                if (LooksLikeShortcutSegment(segment))
                {
                    lastStart = open;
                    lastEnd = close + 1;
                }
                idx = close + 1;
            }

            if (lastStart < 0)
            {
                subtitle = src.Trim();
                shortcuts = "";
                return;
            }

            shortcuts = src.Substring(lastStart, lastEnd - lastStart).Trim();
            string before = src.Substring(0, lastStart).Trim();
            string after = src.Substring(lastEnd).Trim();
            if (after == ".")
                after = "";

            string rem = before.Length == 0 ? after
                : after.Length == 0 ? before
                : before + " " + after;
            rem = rem.Trim();
            if (rem == ".")
                rem = "";
            else if (rem.EndsWith(" .", StringComparison.Ordinal))
                rem = rem.Substring(0, rem.Length - 2).TrimEnd();

            subtitle = rem;
        }

        private static bool LooksLikeShortcutSegment(string segment)
        {
            if (segment.IndexOf("Ctrl", StringComparison.Ordinal) >= 0
                || segment.IndexOf("ESC", StringComparison.Ordinal) >= 0
                || segment.IndexOf("Esc", StringComparison.Ordinal) >= 0)
                return true;
            for (int i = 0; i < segment.Length - 1; i++)
                if (segment[i] == 'F' && segment[i + 1] >= '0' && segment[i + 1] <= '9'
                    && (i == 0 || !char.IsLetterOrDigit(segment[i - 1])))
                    return true;
            return false;
        }

        /// <summary>
        /// Đặt kích thước dialog sao cho vùng Body (không trừ Padding — control đặt tọa độ tuyệt đối không bị Padding đẩy)
        /// đúng widthAt96×heightAt96 ở 96 DPI, nhân theo DPI. Dùng cho dialog có kích thước nội dung ghi trong spec.
        /// </summary>
        protected void FitBody(int widthAt96, int heightAt96)
        {
            float s = Dpi;
            ClientSize = new Size((int)(widthAt96 * s) + Padding.Horizontal, (int)(heightAt96 * s) + ChromeHeight);
        }

        /// <summary>
        /// Co dialog để một trang của <paramref name="tabs"/> đúng bằng kích thước nội dung (96 DPI).
        /// Đo trang thật rồi bù chênh lệch, nên header/dải mô tả/tab/viền/chân tự được tính.
        /// </summary>
        protected void FitTabs(TabControl tabs, TabPage page, int widthAt96, int heightAt96)
        {
            float s = Dpi;
            PerformLayout();
            _body.PerformLayout();
            tabs.PerformLayout();
            int dw = (int)(widthAt96 * s) - page.ClientSize.Width;
            int dh = (int)(heightAt96 * s) - page.ClientSize.Height;
            if (dw == 0 && dh == 0)
                return;
            Point loc = Location;
            ClientSize = new Size(ClientSize.Width + dw, ClientSize.Height + dh);
            Location = new Point(loc.X - dw / 2, Math.Max(0, loc.Y - dh / 2));
        }

        /// <summary>
        /// Thu hẹp khoảng cách/lề của hàng nút chân hộp để đủ 4 nút trong dialog hẹp (vd. nhóm 434 px).
        /// Gọi sau khi đã AddButton xong.
        /// </summary>
        protected void CompactFooter()
        {
            float s = Dpi;
            int padX = (int)(6 * s);
            int gap = (int)(4 * s);
            _buttons.Padding = new Padding(padX, (int)(8 * s), padX, (int)(8 * s));
            int total = padX * 2;
            foreach (Control c in _buttons.Controls)
            {
                c.Margin = new Padding(0, 0, gap, 0);
                total += c.Width + gap;
            }
            int avail = ClientSize.Width - Padding.Horizontal;
            if (avail > 0 && total > avail)
            {
                total = padX * 2;
                foreach (Control c in _buttons.Controls)
                {
                    // Chỗ FlatButton cần: lề 8+8, icon 18, cách 6, đệm đo chữ 4, viền 4 (= 48); không icon 24.
                    var fb = c as FlatButton;
                    int extra = fb != null && fb.Icon != null ? 48 : 24;
                    int natural = (int)Math.Ceiling(TextRenderer.MeasureText(c.Text ?? "", c.Font).Width + extra * s);
                    int target = Math.Max((int)Math.Round(72 * s), natural);
                    if (target < c.Width)
                        c.Width = target;
                    total += c.Width + gap;
                }
                // Co hết cỡ chữ vẫn không vừa: nới hộp thay vì cắt chữ nút.
                if (total > avail)
                    ClientSize = new Size(ClientSize.Width + (total - avail), ClientSize.Height);
            }
        }

        protected float Dpi
        {
            get { return DeviceDpi / 96f; }
        }

        /// <summary>
        /// Thêm nút vào chân hộp thoại. Nút đầu tiên được thêm nằm ngoài cùng bên phải.
        /// Tự gán icon và vai trò theo chữ nút (spec style-v8 V2); kind = "danger" luôn giữ "danger".
        /// </summary>
        protected FlatButton AddButton(string text, string kind, EventHandler onClick)
        {
            float s = Dpi;
            string iconName;
            string effectiveTag;
            ResolveFooterButtonStyle(text, kind, out iconName, out effectiveTag);
            Image icon = iconName != null ? IconCatalog.Named(iconName) : null;
            int extraAt96 = icon != null ? 48 : 28;
            int widthAt96 = (int)Math.Ceiling(Math.Max(110f, TextRenderer.MeasureText(text ?? "", Font).Width / s + extraAt96));
            var b = new FlatButton
            {
                Text = text,
                Tag = effectiveTag,
                Icon = icon,
                Size = new Size((int)Math.Round(widthAt96 * s), (int)Math.Round(40 * s)),
                Margin = new Padding(0, 0, (int)(8 * s), 0),
                Radius = (int)(7 * s)
            };
            if (onClick != null)
                b.Click += onClick;
            NoteFooterButtonForEnterNav(text);
            _buttons.Controls.Add(b);
            return b;
        }

        /// <summary>
        /// Chọn icon và thẻ màu vai trò cho nút chân hộp thoại theo quy tắc ưu tiên spec style-v8 V2.
        /// So sánh hoa/thường theo <see cref="CultureInfo"/> vi-VN; nhóm xám ("neutral") chỉ khớp đúng tên nút đóng hộp
        /// (sau khi bỏ một cụm "(…)" ở cuối nếu có). Nếu lớp con truyền <paramref name="kind"/> = "danger" thì luôn giữ "danger".
        /// </summary>
        internal static void ResolveFooterButtonStyle(string text, string kind, out string iconName, out string effectiveTag)
        {
            string t = (text ?? "").Trim();
            string core = StripTrailingParens(t);
            iconName = null;
            effectiveTag = kind;

            if (StartsWithVi(t, "Lưu & Mới") || StartsWithVi(t, "Lưu&Mới"))
            {
                iconName = "plus";
            }
            else if (StartsWithVi(t, "Lưu & In")
                || StartsWithVi(t, "Lưu & Xem in")
                || EqualsVi(t, "In")
                || StartsWithVi(t, "In ")
                || EqualsVi(t, "Xem in")
                || StartsWithVi(t, "Xem in "))
            {
                iconName = "print";
            }
            else if (StartsWithVi(t, "Lưu")
                || StartsWithVi(t, "Đồng ý")
                || StartsWithVi(t, "OK")
                || StartsWithVi(t, "Chấp nhận")
                || StartsWithVi(t, "Ghi dữ liệu"))
            {
                iconName = "approve";
            }
            else if (EqualsVi(core, "Đóng")
                || EqualsVi(core, "Hủy")
                || EqualsVi(core, "Hủy bỏ")
                || EqualsVi(core, "Thoát")
                || EqualsVi(core, "Thôi"))
            {
                iconName = "cancel";
                effectiveTag = "neutral";
            }
            else if (StartsWithVi(t, "Xóa"))
            {
                iconName = "delete_row";
                effectiveTag = "danger";
            }

            if (string.Equals(kind, "danger", StringComparison.Ordinal))
                effectiveTag = "danger";
        }

        private static string StripTrailingParens(string text)
        {
            if (text.EndsWith(")", StringComparison.Ordinal))
            {
                int open = text.LastIndexOf('(');
                if (open > 0)
                    return text.Substring(0, open).TrimEnd();
            }
            return text;
        }

        private static bool EqualsVi(string a, string b)
        {
            return string.Compare(a, b, ViCulture, CompareOptions.IgnoreCase) == 0;
        }

        private static bool StartsWithVi(string text, string prefix)
        {
            return ViCulture.CompareInfo.IsPrefix(text, prefix, CompareOptions.IgnoreCase);
        }

        // BaseForm gọi khi đổi theme.
        protected override void ApplyFormTheme()
        {
            ApplyDialogTheme();
        }

        /// <summary>Tô lại toàn bộ cây control. Lớp con có control tự vẽ riêng thì ghi đè và gọi base trước.</summary>
        protected virtual void ApplyDialogTheme()
        {
            ThemeTokens t = ThemeManager.Current;
            BackColor = t.Background;
            ForeColor = t.Text;
            _header.BackColor = t.Primary;
            _header.ForeColor = t.OnPrimary;
            _subtitleBar.BackColor = t.Surface;
            _subtitleBar.ForeColor = t.Text;
            ThemeApplier.Apply(_footer, t);
            ThemeApplier.Apply(_body, t, t.Surface);
            // Nút nằm trên nền chân hộp (không phải nền thân).
            foreach (Control c in _buttons.Controls)
            {
                var fb = c as FlatButton;
                if (fb != null)
                {
                    fb.SurfaceColor = _footer.BackColor;
                    fb.Invalidate();
                }
            }
            Invalidate(true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _shortcutFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
