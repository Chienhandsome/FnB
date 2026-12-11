using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Dòng chọn ảnh của màn Cấu hình.</summary>
    internal sealed partial class ConfigDialog
    {
        private Control BuildImageRow(ConfigItem it, int full, float s)
        {
            string name = it.Name;
            int h = (int)(96 * s);
            var row = new Panel { Width = full, Height = h, Margin = new Padding(0, 0, 4, 0), Tag = "surface" };
            row.Controls.Add(new Label { Text = it.Caption, AutoSize = false, Left = 0, Top = 0, Width = (int)(full * 0.5) - 6, Height = (int)(34 * s) });
            var pic = new PictureBox
            {
                Left = (int)(full * 0.5),
                Top = (int)(3 * s),
                Width = (int)(110 * s),
                Height = (int)(86 * s),
                SizeMode = PictureBoxSizeMode.Zoom,
                BorderStyle = BorderStyle.FixedSingle
            };
            ShowImage(pic, _vm.LoadImage(it));
            row.Controls.Add(pic);
            var choose = new FlatButton { Text = "Chọn…", Left = pic.Right + (int)(8 * s), Top = pic.Top, Width = (int)(80 * s), Height = (int)(34 * s), Radius = (int)(7 * s) };
            choose.Click += delegate
            {
                byte[] cur = _vm.LoadImage(it);
                byte[] data;
                if (!ImagePickerDialog.Pick(this, "Chọn ảnh", cur, out data))
                    return;
                try
                {
                    ShowImage(pic, data);
                }
                catch (Exception)
                {
                    Msg.Warning(this, ImageUtil.LoadError);
                    return;
                }
                _vm.Set(name, data);
                UpdateSaveButton();
            };
            row.Controls.Add(choose);
            var clear = new FlatButton { Text = "Bỏ ảnh", Left = choose.Left, Top = choose.Bottom + (int)(6 * s), Width = (int)(80 * s), Height = (int)(34 * s), Radius = (int)(7 * s) };
            clear.Click += delegate
            {
                ShowImage(pic, null);
                _vm.Set(name, null);
                UpdateSaveButton();
            };
            row.Controls.Add(clear);
            return row;
        }

        private static void ShowImage(PictureBox pic, byte[] data)
        {
            if (pic.Image != null)
            {
                pic.Image.Dispose();
                pic.Image = null;
            }
            if (data == null || data.Length == 0)
                return;
            using (var ms = new MemoryStream(data))
            using (Image img = Image.FromStream(ms))
                pic.Image = new Bitmap(img);
        }
    }
}
