using System;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Phím tắt, âm báo, chép nội dung và đóng hộp của <see cref="TouchMessageBox"/>.</summary>
    internal sealed partial class TouchMessageBox
    {
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            UpdateSelectedVisuals();
            if (!Msg.SilentForTest)
            {
                if (_iconKind == MessageBoxIcon.Error)
                    SystemSounds.Hand.Play();
                else if (_iconKind == MessageBoxIcon.Warning)
                    SystemSounds.Exclamation.Play();
                else if (_iconKind == MessageBoxIcon.Information)
                    SystemSounds.Asterisk.Play();
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Enter || keyData == Keys.Space)
            {
                if (_selectedIndex >= 0 && _selectedIndex < _choices.Count)
                    _choices[_selectedIndex].PerformClick();
                return true;
            }
            if (keyData == Keys.Escape)
            {
                if (_kind != MessageBoxButtons.YesNo)
                    Close();
                return true;
            }
            if (_choices.Count > 1 && (keyData == Keys.Right || keyData == Keys.Tab))
            {
                _selectedIndex = (_selectedIndex + 1) % _choices.Count;
                UpdateSelectedVisuals();
                return true;
            }
            if (_choices.Count > 1 && (keyData == Keys.Left || keyData == (Keys.Shift | Keys.Tab)))
            {
                _selectedIndex = (_selectedIndex - 1 + _choices.Count) % _choices.Count;
                UpdateSelectedVisuals();
                return true;
            }
            if (keyData == (Keys.Control | Keys.C) || keyData == (Keys.Control | Keys.Insert))
            {
                CopyToClipboard();
                return true;
            }
            if ((_kind == MessageBoxButtons.YesNo || _kind == MessageBoxButtons.YesNoCancel)
                && (keyData == Keys.Y || keyData == Keys.N))
            {
                _choices[keyData == Keys.Y ? 0 : 1].PerformClick();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void CopyToClipboard()
        {
            const string line = "---------------------------";
            var sb = new StringBuilder();
            sb.AppendLine(line).AppendLine(Text).AppendLine(line).AppendLine(_text).AppendLine(line);
            try
            {
                Clipboard.SetText(sb.ToString());
            }
            catch (ExternalException)
            {
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_chosen && e.CloseReason == CloseReason.UserClosing)
            {
                if (_kind == MessageBoxButtons.YesNo)
                    e.Cancel = true;
                else
                    DialogResult = _kind == MessageBoxButtons.OK ? DialogResult.OK : DialogResult.Cancel;
            }
            base.OnFormClosing(e);
        }
    }
}
