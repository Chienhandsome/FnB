using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest đợt ST2 của spec style chung (docs/specs/style-chung.md): viền theme cho ô chữ/ô số/ô chọn,
    /// ô số không spinner (S3), nhãn và ô ngày màn Quản lý bán hàng không bị cắt.
    /// </summary>
    public static partial class SelfTest
    {
        private static void StyleSt2Tests(string db)
        {
            StyleSt2_InputBorders();
            StyleSt2_NumberBoxNoSpinner();
            StyleSt2_SalesManageLabels(db);
        }

        // ST2-1: TextBox, NumberBox, ComboBox thô sau ThemeApplier có viền theme, giữ viền 1px; ô con của NumberBox không bị tô viền.
        private static void StyleSt2_InputBorders()
        {
            bool ok;
            string detail;
            try
            {
                using (Form host = MakeOffscreenHost())
                {
                    var txt = new TextBox { Bounds = new Rectangle(10, 10, 160, 28) };
                    var num = new NumberBox { Bounds = new Rectangle(10, 50, 160, 28) };
                    var cbo = new ComboBox { Bounds = new Rectangle(10, 90, 160, 28), DropDownStyle = ComboBoxStyle.DropDownList };
                    host.Controls.Add(txt);
                    host.Controls.Add(num);
                    host.Controls.Add(cbo);
                    host.Show();
                    Size txtBefore = txt.Size;
                    ThemeApplier.Apply(host, ThemeManager.Current);
                    Application.DoEvents();
                    TextBox inner = num.InnerEditBox;
                    ok = ThemedBorder.IsAttached(txt) && ThemedBorder.IsAttached(num) && ThemedBorder.IsAttached(cbo)
                        && txt.BorderStyle == BorderStyle.FixedSingle && txt.Size == txtBefore
                        && inner != null && !ThemedBorder.IsAttached(inner) && inner.BorderStyle == BorderStyle.None;
                    detail = "txt=" + ThemedBorder.IsAttached(txt) + ", num=" + ThemedBorder.IsAttached(num) + ", cbo=" + ThemedBorder.IsAttached(cbo)
                        + ", inner=" + (inner == null ? "null" : inner.BorderStyle + "/" + ThemedBorder.IsAttached(inner));
                }
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("ST2-1: ô chữ, ô số, ô chọn thô có viền theme (không đổi kích thước); ô con của ô số không viền", ok, detail);
        }

        // ST2-2: ô số không hiện spinner, ô chữ chiếm hết bề ngang; phím mũi tên vẫn tăng/giảm.
        private static void StyleSt2_NumberBoxNoSpinner()
        {
            bool ok;
            string detail;
            try
            {
                using (Form host = MakeOffscreenHost())
                {
                    var num = new NumberBox { Bounds = new Rectangle(10, 10, 160, 28), Minimum = 0, Maximum = 100, Value = 5 };
                    host.Controls.Add(num);
                    host.Show();
                    num.PerformLayout();
                    Application.DoEvents();
                    TextBox inner = num.InnerEditBox;
                    bool noSpin = !num.SpinnerVisibleForTest;
                    bool fullWidth = inner != null && inner.Width >= num.ClientSize.Width - 2 * inner.Left - 1;
                    num.UpButton();
                    bool up = num.Value == 6;
                    num.DownButton();
                    bool down = num.Value == 5;
                    num.Width = 220;
                    num.PerformLayout();
                    Application.DoEvents();
                    bool resized = !num.SpinnerVisibleForTest && inner != null && inner.Width >= num.ClientSize.Width - 2 * inner.Left - 1;
                    ok = noSpin && fullWidth && up && down && resized;
                    detail = "noSpin=" + noSpin + ", full=" + fullWidth + "(" + (inner == null ? -1 : inner.Width) + "/" + num.ClientSize.Width
                        + "), up=" + up + ", down=" + down + ", resized=" + resized;
                }
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("ST2-2: ô số không spinner, ô chữ chiếm hết bề ngang (cả sau đổi kích thước), tăng/giảm vẫn chạy", ok, detail);
        }

        // ST2-3: màn Quản lý bán hàng: mọi nhãn đủ rộng cho chữ, ô ngày đủ rộng cho dd/MM/yyyy.
        private static void StyleSt2_SalesManageLabels(string db)
        {
            var problems = new List<string>();
            int labels = 0;
            try
            {
                UserSession admin = CreateReportB0AdminSession(db);
                using (Form form = Dialogs.ScreenFactory.Create("preview.salesmanage", admin))
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = new Point(-20000, -20000);
                    form.ShowInTaskbar = false;
                    form.Size = new Size(1366, 768);
                    form.Show();
                    form.PerformLayout();
                    Application.DoEvents();

                    var stack = new Stack<Control>();
                    stack.Push(form);
                    while (stack.Count > 0)
                    {
                        Control c = stack.Pop();
                        foreach (Control child in c.Controls)
                            stack.Push(child);
                        var lbl = c as Label;
                        if (lbl != null && lbl.Visible && !lbl.AutoSize && lbl.Parent is TableLayoutPanel && !string.IsNullOrEmpty(lbl.Text))
                        {
                            labels++;
                            int need = TextRenderer.MeasureText(lbl.Text, lbl.Font).Width;
                            int have = lbl.ClientSize.Width - lbl.Padding.Horizontal;
                            if (need > have)
                                problems.Add("'" + lbl.Text + "' " + need + ">" + have);
                        }
                        var date = c as DateBox;
                        if (date != null && date.Visible)
                        {
                            int need = TextRenderer.MeasureText("00/00/0000", date.Inner.Font).Width;
                            if (date.Inner.Width < need)
                                problems.Add("DateBox " + date.Inner.Width + "<" + need);
                        }
                    }
                    form.Close();
                }
            }
            catch (Exception ex)
            {
                problems.Add(ex.GetType().Name + ": " + ex.Message);
            }
            Check("ST2-3: Quản lý bán hàng 1366x768: nhãn không bị cắt, ô ngày đủ dd/MM/yyyy",
                problems.Count == 0 && labels > 0,
                SingleLine("labels=" + labels + ", lỗi=" + string.Join(" | ", problems.ToArray())));
        }
    }
}
