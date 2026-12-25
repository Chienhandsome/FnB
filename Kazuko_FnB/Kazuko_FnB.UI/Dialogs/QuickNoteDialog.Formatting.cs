using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class QuickNoteDialog
    {
        private static readonly float[] StandardFontSizes =
        {
            8f, 9f, 10f, 11f, 12f, 14f, 16f, 18f, 20f, 22f, 24f, 26f, 28f, 36f, 48f, 72f
        };

        private const int IndentStepAt96 = 24;

        private void PopulateFontFamilies()
        {
            var names = new List<string>();
            foreach (FontFamily ff in FontFamily.Families)
            {
                if (!string.IsNullOrWhiteSpace(ff.Name))
                    names.Add(ff.Name);
            }
            names.Sort(StringComparer.CurrentCultureIgnoreCase);
            _cboFont.Items.Clear();
            foreach (string name in names)
                _cboFont.Items.Add(name);
            int idx = _cboFont.Items.IndexOf(QuickNoteConstants.DefaultFontName);
            if (idx >= 0)
                _cboFont.SelectedIndex = idx;
            else if (_cboFont.Items.Count > 0)
                _cboFont.SelectedIndex = 0;
        }

        private void PopulateFontSizes()
        {
            _cboSize.Items.Clear();
            foreach (float sz in StandardFontSizes)
                _cboSize.Items.Add(sz.ToString("0", CultureInfo.InvariantCulture));
            int idx = _cboSize.Items.IndexOf(QuickNoteConstants.DefaultFontSize.ToString("0", CultureInfo.InvariantCulture));
            if (idx >= 0)
                _cboSize.SelectedIndex = idx;
        }

        private void OnEditorTextChanged(object sender, EventArgs e)
        {
            if (_suppressChanges)
                return;
            _isDirty = true;
            UpdateNavigationUi();
        }

        private void OnEditorSelectionChanged(object sender, EventArgs e)
        {
            SyncToolbarStates();
        }

        private void OnEditorKeyDown(object sender, KeyEventArgs e)
        {
            if (!e.Control || e.Alt)
                return;
            if (e.KeyCode == Keys.B)
            {
                ToggleStyle(FontStyle.Bold);
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.I)
            {
                ToggleStyle(FontStyle.Italic);
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.U)
            {
                ToggleStyle(FontStyle.Underline);
                e.SuppressKeyPress = true;
            }
        }

        private void OnFontFamilyChanged(object sender, EventArgs e)
        {
            if (_suppressFormatEvents || _suppressChanges || _cboFont.SelectedItem == null)
                return;
            string family = Convert.ToString(_cboFont.SelectedItem);
            if (string.IsNullOrEmpty(family))
                return;
            Font current = _editor.SelectionFont ?? _defaultNoteFont;
            if (string.Equals(current.FontFamily.Name, family, StringComparison.OrdinalIgnoreCase) && _editor.SelectionFont != null)
                return;
            ApplyFontChange(family, current.Size, current.Style);
        }

        private void OnFontSizeChanged(object sender, EventArgs e)
        {
            if (_suppressFormatEvents || _suppressChanges || _cboSize.SelectedItem == null)
                return;
            float size;
            if (!float.TryParse(Convert.ToString(_cboSize.SelectedItem), NumberStyles.Float, CultureInfo.InvariantCulture, out size) || size <= 0f)
                return;
            Font current = _editor.SelectionFont ?? _defaultNoteFont;
            if (Math.Abs(current.Size - size) < 0.05f && _editor.SelectionFont != null)
                return;
            ApplyFontChange(current.FontFamily.Name, size, current.Style);
        }

        private void OnBoldClick(object sender, EventArgs e)
        {
            ToggleStyle(FontStyle.Bold);
        }

        private void OnItalicClick(object sender, EventArgs e)
        {
            ToggleStyle(FontStyle.Italic);
        }

        private void OnUnderlineClick(object sender, EventArgs e)
        {
            ToggleStyle(FontStyle.Underline);
        }

        private void OnStrikeoutClick(object sender, EventArgs e)
        {
            ToggleStyle(FontStyle.Strikeout);
        }

        private void OnAlignLeftClick(object sender, EventArgs e)
        {
            ApplyAlignment(HorizontalAlignment.Left);
        }

        private void OnAlignCenterClick(object sender, EventArgs e)
        {
            ApplyAlignment(HorizontalAlignment.Center);
        }

        private void OnAlignRightClick(object sender, EventArgs e)
        {
            ApplyAlignment(HorizontalAlignment.Right);
        }

        private void OnBulletClick(object sender, EventArgs e)
        {
            _editor.Focus();
            _editor.SelectionBullet = !_editor.SelectionBullet;
            MarkFormatDirty();
        }

        private void OnOutdentClick(object sender, EventArgs e)
        {
            _editor.Focus();
            int step = S(IndentStepAt96, Dpi);
            int next = Math.Max(0, _editor.SelectionIndent - step);
            if (next != _editor.SelectionIndent)
            {
                _editor.SelectionIndent = next;
                MarkFormatDirty();
            }
        }

        private void OnIndentClick(object sender, EventArgs e)
        {
            _editor.Focus();
            int step = S(IndentStepAt96, Dpi);
            _editor.SelectionIndent = _editor.SelectionIndent + step;
            MarkFormatDirty();
        }

        private void OnInsertTimeClick(object sender, EventArgs e)
        {
            DateTime now = NowProviderForTest != null ? NowProviderForTest() : ServerClock.Now;
            string stamp = QuickNoteRules.FormatTimestampInsert(_userName, now);
            _editor.Focus();
            _editor.SelectedText = stamp;
            MarkFormatDirty();
        }

        private void OnInsertRuleClick(object sender, EventArgs e)
        {
            _editor.Focus();
            int pos = _editor.SelectionStart;
            string text = _editor.Text ?? "";
            string before = pos > 0 && pos <= text.Length ? text.Substring(0, pos) : "";
            _editor.SelectedText = QuickNoteRules.BuildHorizontalRuleInsert(before);
            MarkFormatDirty();
        }

        private void ToggleStyle(FontStyle flag)
        {
            _editor.Focus();
            Font current = _editor.SelectionFont ?? _defaultNoteFont;
            FontStyle nextStyle = (current.Style & flag) == flag
                ? (current.Style & ~flag)
                : (current.Style | flag);
            ApplyFontChange(current.FontFamily.Name, current.Size, nextStyle);
        }

        private void ApplyFontChange(string familyName, float size, FontStyle style)
        {
            _editor.Focus();
            using (Font next = CreateFontSafe(familyName, size, style))
            {
                if (next != null)
                    _editor.SelectionFont = next;
            }
            MarkFormatDirty();
        }

        private void ApplyAlignment(HorizontalAlignment align)
        {
            _editor.Focus();
            _editor.SelectionAlignment = align;
            MarkFormatDirty();
        }

        private void MarkFormatDirty()
        {
            _isDirty = true;
            UpdateNavigationUi();
            SyncToolbarStates();
        }

        private void SyncToolbarStates()
        {
            if (_editor == null)
                return;
            _suppressFormatEvents = true;
            try
            {
                Font f = _editor.SelectionFont;
                _btnBold.Selected = f != null && f.Bold;
                _btnItalic.Selected = f != null && f.Italic;
                _btnUnderline.Selected = f != null && f.Underline;
                _btnStrikeout.Selected = f != null && f.Strikeout;

                HorizontalAlignment align = _editor.SelectionAlignment;
                _btnAlignLeft.Selected = align == HorizontalAlignment.Left;
                _btnAlignCenter.Selected = align == HorizontalAlignment.Center;
                _btnAlignRight.Selected = align == HorizontalAlignment.Right;
                _btnBullet.Selected = _editor.SelectionBullet;

                if (f != null)
                {
                    int fontIdx = _cboFont.Items.IndexOf(f.FontFamily.Name);
                    if (fontIdx >= 0 && _cboFont.SelectedIndex != fontIdx)
                        _cboFont.SelectedIndex = fontIdx;
                    string sizeText = Math.Round(f.Size).ToString("0", CultureInfo.InvariantCulture);
                    int sizeIdx = _cboSize.Items.IndexOf(sizeText);
                    if (sizeIdx >= 0 && _cboSize.SelectedIndex != sizeIdx)
                        _cboSize.SelectedIndex = sizeIdx;
                }
            }
            finally
            {
                _suppressFormatEvents = false;
            }
        }

        private bool IsCurrentNoteEmpty()
        {
            if (_editor == null)
                return true;
            bool hasList = _editor.SelectionBullet || QuickNoteRules.ContainsBulletRtf(_editor.Rtf);
            return QuickNoteRules.IsNoteEmpty(_editor.Text, hasList);
        }

        private static Font CreateFontSafe(string familyName, float size, FontStyle style)
        {
            try
            {
                using (var fam = new FontFamily(familyName))
                {
                    if (fam.IsStyleAvailable(style))
                        return new Font(fam, size, style);
                    if (fam.IsStyleAvailable(FontStyle.Regular))
                        return new Font(fam, size, FontStyle.Regular);
                }
            }
            catch (ArgumentException)
            {
            }
            return new Font(QuickNoteConstants.DefaultFontName, size, style);
        }

        internal static byte[] CreateEmptyRtfBytes()
        {
            using (var rtb = new RichTextBox())
            using (var defaultFont = new Font(QuickNoteConstants.DefaultFontName, QuickNoteConstants.DefaultFontSize))
            {
                rtb.Font = defaultFont;
                rtb.Clear();
                return ExportRtfBytes(rtb);
            }
        }

        internal static byte[] ExportRtfBytes(RichTextBox editor)
        {
            using (var ms = new MemoryStream())
            {
                editor.SaveFile(ms, RichTextBoxStreamType.RichText);
                return ms.ToArray();
            }
        }

        internal static void ImportRtfBytes(RichTextBox editor, byte[] data, Font defaultFont)
        {
            editor.Clear();
            editor.Font = defaultFont;
            if (data == null || data.Length == 0)
                return;
            try
            {
                using (var ms = new MemoryStream(data))
                    editor.LoadFile(ms, RichTextBoxStreamType.RichText);
            }
            catch (ArgumentException)
            {
                editor.Text = Encoding.UTF8.GetString(data);
            }
        }
    }
}
