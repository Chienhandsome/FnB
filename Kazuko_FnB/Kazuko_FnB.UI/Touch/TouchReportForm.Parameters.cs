using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Cột tham số của <see cref="TouchReportForm"/>: dải lọc của màn desktop được chuyển sang cột trái, phóng cỡ chạm,
    /// và tự tải lại khi đổi tham số.
    /// </summary>
    internal sealed partial class TouchReportForm
    {
        private readonly Timer _reloadTimer = new Timer { Interval = 400 };
        private bool _loading;

        private void BuildParameterColumn()
        {
            float s = DeviceDpi / 96f;
            var flow = _bar as FlowLayoutPanel;
            if (flow != null)
            {
                flow.FlowDirection = FlowDirection.TopDown;
                flow.WrapContents = false;
                flow.AutoSize = false;
                flow.AutoScroll = true;
            }
            _bar.Dock = DockStyle.Fill;

            var children = FlattenFilterGroups();
            foreach (Control c in children)
            {
                if (c is FlatButton && MoveOrHideActionButton((FlatButton)c))
                    continue;
                MakeTouchSized(c, s);
            }
            HookValueChanges(_bar);

            _btnLoad.Font = TouchPalette.CreateHeadingFont(1f, System.Drawing.FontStyle.Bold);
            _btnLoad.FillColor = TouchPalette.NumpadOkBack;
            _btnLoad.ForeColor = TouchPalette.TextLight;
            _btnLoad.Icon = IconCatalog.Named("refresh");
            _btnLoad.Dock = DockStyle.Bottom;
            _btnLoad.Height = Math.Max(50, (int)(58 * s));
            _btnLoad.Click += delegate { LoadReport(); };

            _filterPane.BackColor = TouchPalette.BillSurface;
            _filterPane.Controls.Add(_bar);
            _filterPane.Controls.Add(_btnLoad);
            _bar.BringToFront();
            _filterPane.SizeChanged += delegate { StretchFields(); };

            _reloadTimer.Tick += delegate
            {
                _reloadTimer.Stop();
                if (RequiredFieldsFilled())
                    LoadReport();
            };
        }

        /// <summary>Tách các khối nhãn + ô của màn desktop ra để mỗi nhãn, mỗi ô nằm một dòng trong cột.</summary>
        private List<Control> FlattenFilterGroups()
        {
            var children = new List<Control>();
            var groups = new List<Control>();
            foreach (Control c in _bar.Controls)
            {
                if (c.GetType() != typeof(FlowLayoutPanel))
                {
                    children.Add(c);
                    continue;
                }
                groups.Add(c);
                foreach (Control child in c.Controls)
                    children.Add(child);
            }
            // Cặp "Ngày" + "Từ": bỏ nhãn chung cho đỡ tốn chỗ.
            for (int i = children.Count - 2; i >= 0; i--)
            {
                if (children[i] is Label && children[i + 1] is Label && children[i + 1].Text == "Từ")
                {
                    children[i + 1].Text = children[i].Text + " từ";
                    children[i].Dispose();
                    children.RemoveAt(i);
                }
            }
            _bar.Controls.Clear();
            _bar.Controls.AddRange(children.ToArray());
            foreach (Control group in groups)
                group.Dispose();
            return children;
        }

        /// <summary>Nút thao tác của màn desktop: In và Xuất đưa lên thanh công cụ, các nút còn lại ẩn.</summary>
        private bool MoveOrHideActionButton(FlatButton button)
        {
            if (button.Text == "In")
                _btnPrint = button;
            else if (button.Text == "Xuất Excel")
                _btnExport = button;
            else if (button.Text.StartsWith("Tải dữ liệu", StringComparison.Ordinal)
                || button.Text == "Xem trước" || button.Text == "Bảng dữ liệu")
            {
                button.Visible = false;
                return true;
            }
            else
                return false;
            _bar.Controls.Remove(button);
            button.SurfaceColor = TouchPalette.MapBackground;
            return true;
        }

        private void MakeTouchSized(Control control, float s)
        {
            control.Font = _fieldFont;
            control.Margin = new Padding((int)(6 * s), (int)(3 * s), (int)(6 * s), (int)(3 * s));
            var input = control as InputBox;
            if (input != null)
                input.Inner.Font = _fieldFont;
            var date = control as DateBox;
            if (date != null)
                date.Inner.Font = _fieldFont;
            foreach (Control child in control.Controls)
                child.Font = _fieldFont;
            if (control is Label)
                control.Height = (int)(24 * s);
            else if (!(control is CheckBox))
                control.Height = (int)(38 * s);
        }

        private void StretchFields()
        {
            float s = DeviceDpi / 96f;
            int width = Math.Max(60, _filterPane.ClientSize.Width - (int)(34 * s));
            foreach (Control c in _bar.Controls)
            {
                if (c is Label)
                    ((Label)c).AutoSize = false;
                if (!(c is CheckBox) && !(c is FlatButton))
                    c.Width = width;
            }
        }

        private void HookValueChanges(Control parent)
        {
            string caption = "";
            foreach (Control c in parent.Controls)
            {
                if (c is Label)
                {
                    caption = c.Text ?? "";
                    continue;
                }
                // Đổi mẫu in đã được màn desktop tự dựng lại trang.
                if (caption.IndexOf("Mẫu", StringComparison.OrdinalIgnoreCase) < 0)
                    HookControl(c);
                caption = "";
            }
        }

        private void HookControl(Control control)
        {
            var date = control as DateBox;
            var combo = control as ComboBox;
            var check = control as CheckBox;
            if (date != null)
                date.ValueChanged += delegate { ScheduleReload(); };
            else if (combo != null)
                combo.SelectedIndexChanged += delegate { ScheduleReload(); };
            else if (check != null)
                check.CheckedChanged += delegate { ScheduleReload(); };
            else
                foreach (Control child in control.Controls)
                    HookControl(child);
        }

        private void ScheduleReload()
        {
            if (_loading)
                return;
            _reloadTimer.Stop();
            _reloadTimer.Start();
        }

        /// <summary>Ô bắt buộc có nhãn kết thúc bằng "*"; còn trống thì chưa tự tải để không bật báo lỗi.</summary>
        private bool RequiredFieldsFilled()
        {
            bool required = false;
            foreach (Control c in _bar.Controls)
            {
                if (c is Label)
                {
                    required = (c.Text ?? "").TrimEnd().EndsWith("*", StringComparison.Ordinal);
                    continue;
                }
                if (required && !HasValue(c))
                    return false;
                required = false;
            }
            return true;
        }

        private static bool HasValue(Control control)
        {
            var date = control as DateBox;
            if (date != null)
                return date.Inner.Text.IndexOfAny("0123456789".ToCharArray()) >= 0;
            var input = control as InputBox;
            if (input != null)
                return input.Inner.Text.Trim().Length > 0;
            var combo = control as ComboBox;
            if (combo != null)
                return combo.Text.Trim().Length > 0;
            foreach (Control child in control.Controls)
            {
                if (child is ComboBox)
                    return HasValue(child);
            }
            return true;
        }

        private void LoadReport()
        {
            if (_loading)
                return;
            _loading = true;
            try
            {
                _report.ApplyParametersAndLoad(null);
                FitPage();
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không tải được báo cáo: " + UserError.Text(ex));
            }
            finally
            {
                _loading = false;
            }
        }

        private void DisposeParameterColumn()
        {
            _reloadTimer.Stop();
            _reloadTimer.Dispose();
        }
    }
}
