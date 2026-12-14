using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest đợt ST4 của spec style chung (docs/specs/style-chung.md): CheckBox/RadioButton/GroupBox/ListBox tự vẽ theo theme,
    /// không còn TabControl thô, màu lịch đặt phòng (S6) đi theo theme.
    /// </summary>
    public static partial class SelfTest
    {
        private static void StyleSt4Tests(string db)
        {
            ThemeTokens saved = ThemeManager.Current;
            try
            {
                StyleSt4_TogglePaint();
                StyleSt4_GroupAndListPaint();
                StyleSt4_NoRawControls();
                StyleSt4_CalendarColors();
                StyleSt4_TogglesClearBackground();
            }
            finally
            {
                if (!ReferenceEquals(ThemeManager.Current, saved))
                    ThemeManager.Apply(saved);
            }
        }

        private static Bitmap RenderControl(Control c)
        {
            var bmp = new Bitmap(c.Width, c.Height);
            c.DrawToBitmap(bmp, new Rectangle(0, 0, c.Width, c.Height));
            return bmp;
        }

        private static bool CloseTo(Color a, Color b)
        {
            return Math.Abs(a.R - b.R) <= 6 && Math.Abs(a.G - b.G) <= 6 && Math.Abs(a.B - b.B) <= 6;
        }

        // ST4-1: ô tick/nút tròn vẽ theo theme: chọn → nền/chấm Primary, chưa chọn → nền Surface; đổi theme đổi màu.
        private static void StyleSt4_TogglePaint()
        {
            bool ok = true;
            string detail = "";
            try
            {
                foreach (ThemeTokens t in new[] { BuiltInThemes.Orange, BuiltInThemes.Ocean })
                {
                    ThemeManager.Apply(t);
                    using (Form host = MakeOffscreenHost())
                    {
                        var on = new ThemedCheckBox { Text = "A", Checked = true, Bounds = new Rectangle(10, 10, 160, 24) };
                        var off = new ThemedCheckBox { Text = "B", Checked = false, Bounds = new Rectangle(10, 40, 160, 24) };
                        var rOn = new ThemedRadioButton { Text = "C", Checked = true, Bounds = new Rectangle(10, 70, 160, 24) };
                        var rOff = new ThemedRadioButton { Text = "D", Checked = false, Bounds = new Rectangle(10, 100, 160, 24) };
                        host.Controls.AddRange(new Control[] { on, off, rOn, rOff });
                        ThemeApplier.Apply(host, t);
                        host.Show();
                        Application.DoEvents();
                        float s = on.DeviceDpi / 96f;
                        int glyph = (int)Math.Round(16 * s);
                        int gy = (24 - glyph) / 2;
                        int cx = 1 + glyph / 2;
                        int cy = gy + glyph / 2;
                        int corner = 1 + (int)Math.Round(3 * s);
                        using (Bitmap b1 = RenderControl(on))
                        using (Bitmap b2 = RenderControl(off))
                        using (Bitmap b3 = RenderControl(rOn))
                        using (Bitmap b4 = RenderControl(rOff))
                        {
                            bool a = CloseTo(b1.GetPixel(corner, gy + (int)Math.Round(3 * s)), t.Primary);
                            bool b = CloseTo(b2.GetPixel(corner, gy + (int)Math.Round(3 * s)), t.Surface);
                            bool c = CloseTo(b3.GetPixel(cx, cy), t.Primary);
                            bool d = CloseTo(b4.GetPixel(cx, cy), t.Surface);
                            if (!(a && b && c && d))
                            {
                                ok = false;
                                detail += t.Name + ":" + a + "/" + b + "/" + c + "/" + d + " ";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("ST4-1: ThemedCheckBox/ThemedRadioButton vẽ theo theme (chọn = Primary, chưa chọn = Surface), đổi theme đổi màu", ok, SingleLine(detail));
        }

        // ST4-2: ThemedGroupBox vẽ khung (không còn nền trống), ThemedListBox tô dòng chọn bằng Primary.
        private static void StyleSt4_GroupAndListPaint()
        {
            bool ok = true;
            string detail = "";
            try
            {
                foreach (ThemeTokens t in new[] { BuiltInThemes.Orange, BuiltInThemes.Ocean })
                {
                    ThemeManager.Apply(t);
                    using (Form host = MakeOffscreenHost())
                    {
                        var grp = new ThemedGroupBox { Text = "Nhóm", Bounds = new Rectangle(10, 10, 200, 80) };
                        var list = new ThemedListBox { Bounds = new Rectangle(10, 100, 200, 120), IntegralHeight = false };
                        list.Items.AddRange(new object[] { "Một", "Hai", "Ba" });
                        list.SelectedIndex = 1;
                        host.Controls.AddRange(new Control[] { grp, list });
                        ThemeApplier.Apply(host, t);
                        host.Show();
                        Application.DoEvents();
                        bool frame;
                        using (Bitmap bg = RenderControl(grp))
                        {
                            // Đường khung dưới cùng phải khác nền cha ở giữa cạnh dưới.
                            Color parent = host.BackColor;
                            frame = false;
                            for (int y = grp.Height - 3; y < grp.Height; y++)
                                if (!CloseTo(bg.GetPixel(grp.Width / 2, y), parent))
                                    frame = true;
                        }
                        bool sel;
                        using (Bitmap bl = RenderControl(list))
                        {
                            int row = 1 + list.ItemHeight + list.ItemHeight / 2;
                            sel = CloseTo(bl.GetPixel(list.Width - 20, row), t.Primary);
                        }
                        if (!(frame && sel))
                        {
                            ok = false;
                            detail += t.Name + ":frame=" + frame + ",sel=" + sel + " ";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("ST4-2: ThemedGroupBox vẽ khung; ThemedListBox tô dòng chọn bằng Primary", ok, SingleLine(detail));
        }

        // ST4-3: mã không còn tạo CheckBox/RadioButton/GroupBox/TabControl/ListBox/DateTimePicker thô (quét lệnh newobj trong IL của assembly UI).
        // Ngoại lệ có chủ đích: màn đăng nhập (kiểu riêng) danh sách mẫu in và popup thanh chân combo (đều tự vẽ từng dòng).
        private static void StyleSt4_NoRawControls()
        {
            bool ok = true;
            string detail = "";
            try
            {
                var raw = new HashSet<Type>
                {
                    typeof(CheckBox), typeof(RadioButton), typeof(GroupBox), typeof(TabControl), typeof(ListBox), typeof(DateTimePicker)
                };
                var skip = new HashSet<string> { "LoginForm", "PrintTemplateDialog", "LookupFooterPopup" };
                var found = new List<string>();
                Assembly asm = typeof(ThemedCheckBox).Assembly;
                BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
                foreach (Type type in asm.GetTypes())
                {
                    Type top = type;
                    while (top.DeclaringType != null)
                        top = top.DeclaringType;
                    if (skip.Contains(top.Name) || top.Namespace == "Kazuko_FnB.UI.Diagnostics")
                        continue;
                    var methods = new List<MethodBase>(type.GetMethods(flags));
                    methods.AddRange(type.GetConstructors(flags));
                    foreach (MethodBase m in methods)
                    {
                        MethodBody body = m.GetMethodBody();
                        byte[] il = body == null ? null : body.GetILAsByteArray();
                        if (il == null)
                            continue;
                        for (int i = 0; i + 4 < il.Length; i++)
                        {
                            if (il[i] != 0x73)
                                continue;
                            int token = BitConverter.ToInt32(il, i + 1);
                            try
                            {
                                MethodBase target = type.Module.ResolveMethod(token, type.IsGenericType ? type.GetGenericArguments() : null, null);
                                if (target != null && target.IsConstructor && raw.Contains(target.DeclaringType))
                                    found.Add(top.Name + "." + m.Name + "->" + target.DeclaringType.Name);
                            }
                            catch (Exception)
                            {
                                // byte 0x73 nằm trong toán hạng khác, không phải lệnh newobj.
                            }
                        }
                    }
                }
                ok = found.Count == 0;
                detail = ok ? "không còn control thô" : string.Join(" | ", found.ToArray());
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("ST4-3: không còn tạo CheckBox/RadioButton/GroupBox/TabControl/ListBox/DateTimePicker thô (trừ đăng nhập, mẫu in)", ok, SingleLine(detail));
        }

        // ST4-5: ô chọn/nút tròn tự tô nền khi vẽ (ButtonBase đặt cờ Opaque nên .NET không tô hộ): vẽ lên nền "bẩn" rồi
        // vẽ lại với chữ ngắn hơn; không được còn vết chữ cũ hay màu nền bẩn. Selftest vẽ bằng DrawToBitmap nên không bắt được lỗi này.
        private static void StyleSt4_TogglesClearBackground()
        {
            bool ok = true;
            string detail = "";
            try
            {
                using (Form host = MakeOffscreenHost())
                {
                    var cb = new ThemedCheckBox { Text = "Chu dai dai dai dai dai dai dai dai", AutoSize = false, Bounds = new Rectangle(10, 10, 300, 34) };
                    var rb = new ThemedRadioButton { Text = "Chu dai dai dai dai dai dai dai dai", AutoSize = false, Bounds = new Rectangle(10, 50, 300, 34) };
                    host.Controls.AddRange(new Control[] { cb, rb });
                    ThemeApplier.Apply(host, ThemeManager.Current);
                    host.Show();
                    Application.DoEvents();
                    foreach (ButtonBase b in new ButtonBase[] { cb, rb })
                    {
                        using (var bmp = new Bitmap(b.Width, b.Height))
                        using (Graphics g = Graphics.FromImage(bmp))
                        {
                            g.Clear(Color.Magenta); // nền "bẩn": phải bị tô đè hết
                            b.Text = "A";
                            ToggleDrawing.Paint(b, g, b is RadioButton, CheckState.Unchecked, false, false);
                            Color want = ToggleDrawing.OpaqueBack(b);
                            int dirty = 0;
                            for (int x = 120; x < b.Width - 4; x += 7)
                                for (int y = 2; y < b.Height - 2; y += 5)
                                    if (bmp.GetPixel(x, y).ToArgb() != want.ToArgb())
                                        dirty++;
                            if (dirty > 0)
                            {
                                ok = false;
                                detail += b.GetType().Name + ":" + dirty + " điểm còn bẩn ";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("ST4-5: ô chọn và nút tròn tự tô nền khi vẽ (không để vết chữ cũ hay nền bẩn)", ok, SingleLine(detail));
        }

        // ST4-4 (S6): màu lịch đặt phòng lấy từ token và đổi khi đổi theme.
        private static void StyleSt4_CalendarColors()
        {
            bool ok;
            string detail;
            try
            {
                BindingFlags f = BindingFlags.Static | BindingFlags.NonPublic;
                PropertyInfo header = typeof(BookingCalendarView).GetProperty("MonthHeaderBack", f);
                PropertyInfo room = typeof(BookingCalendarView).GetProperty("RoomNameBack", f);
                PropertyInfo today = typeof(BookingCalendarView).GetProperty("TodayBack", f);
                ThemeManager.Apply(BuiltInThemes.Orange);
                Color h1 = (Color)header.GetValue(null, null);
                Color r1 = (Color)room.GetValue(null, null);
                Color t1 = (Color)today.GetValue(null, null);
                ThemeManager.Apply(BuiltInThemes.Ocean);
                Color h2 = (Color)header.GetValue(null, null);
                Color r2 = (Color)room.GetValue(null, null);
                Color t2 = (Color)today.GetValue(null, null);
                // Info giống nhau giữa hai theme nên ô phòng chỉ cần khớp token; tiêu đề và cột hôm nay phải đổi.
                ok = h1 != h2 && t1 != t2
                    && r1 == BuiltInThemes.Orange.Info && r2 == BuiltInThemes.Ocean.Info
                    && h2 == Draw.Mix(BuiltInThemes.Ocean.Surface, BuiltInThemes.Ocean.Primary, 0.14f);
                detail = "header " + h1.Name + "→" + h2.Name + ", room " + r1.Name + "→" + r2.Name;
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("ST4-4: màu lịch đặt phòng (tiêu đề, ô phòng, hôm nay) đi theo token và đổi theo theme", ok, SingleLine(detail));
        }
    }
}
