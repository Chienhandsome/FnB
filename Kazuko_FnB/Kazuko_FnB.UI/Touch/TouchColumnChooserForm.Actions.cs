using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    internal sealed partial class TouchColumnChooserForm
    {
        public static TouchColumnChooserForm CreateForPreview(UserSession session)
        {
            TouchGridConfig cfg = TouchGridDefaults.CreateOrderLineDefault();
            TouchGridTile sample = TouchGridCellRenderer.CreateOrderLinePreviewSampleTile();
            var form = new TouchColumnChooserForm("Dòng hóa đơn", cfg, sample, true);
            form.SuppressPopup = true;
            form.WindowState = FormWindowState.Normal;
            form.Size = new Size(1366, 768);
            return form;
        }

        public void Preview(string option)
        {
            if (string.IsNullOrEmpty(option))
                return;
            Size sz;
            if (TouchModeRunner.ParsePreviewSize(option, out sz))
            {
                WindowState = FormWindowState.Normal;
                Size = sz;
                PerformLayout();
                return;
            }
            if (string.Equals(option, "format=0", StringComparison.OrdinalIgnoreCase))
            {
                _formatPanel.Visible = false;
                _keyboard.Visible = false;
                RefreshFormatControls();
                PerformLayout();
            }
            else if (string.Equals(option, "format=1", StringComparison.OrdinalIgnoreCase))
            {
                _formatPanel.Visible = true;
                RefreshFormatControls();
                PerformLayout();
            }
        }

        private void SplitInitialColumns()
        {
            _unusedCols.Clear();
            _usedCols.Clear();

            var ordered = new List<TouchGridColumnConfig>();
            if (_working.Columns != null)
            {
                for (int i = 0; i < _working.Columns.Count; i++)
                {
                    if (_working.Columns[i] != null)
                        ordered.Add(_working.Columns[i]);
                }
            }
            ordered.Sort((a, b) => a.Order.CompareTo(b.Order));

            for (int i = 0; i < ordered.Count; i++)
            {
                if (ordered[i].Visible)
                    _usedCols.Add(ordered[i]);
                else
                    _unusedCols.Add(ordered[i]);
            }

            _selectedUsedIndex = _usedCols.Count > 0 ? 0 : -1;
            _selectedUnusedIndex = _selectedUsedIndex < 0 && _unusedCols.Count > 0 ? 0 : -1;
        }

        private void WireEvents()
        {
            _unusedGrid.TileTapped += delegate(object sender, TouchTileTapEventArgs e)
            {
                _selectedUnusedIndex = e.Index;
                _selectedUsedIndex = -1;
                RefreshColumnGrids();
                RefreshFormatControls();
            };

            _usedGrid.TileTapped += delegate(object sender, TouchTileTapEventArgs e)
            {
                _selectedUsedIndex = e.Index;
                _selectedUnusedIndex = -1;
                RefreshColumnGrids();
                RefreshFormatControls();
            };

            _btnAdd.Click += delegate { DoAddSelected(); };
            _btnRemove.Click += delegate { DoRemoveSelected(); };
            _btnRemoveAll.Click += delegate { DoRemoveAll(); };
            _btnMoveUp.Click += delegate { DoMoveUsed(-1); };
            _btnMoveDown.Click += delegate { DoMoveUsed(1); };

            _btnAlignLeft.Click += delegate { SetSelectedAlign(TouchGridColumnAlign.Left); };
            _btnAlignRight.Click += delegate { SetSelectedAlign(TouchGridColumnAlign.Right); };
            _btnBold.Click += delegate { SetSelectedStyle(true); };
            _btnItalic.Click += delegate { SetSelectedStyle(false); };
            _btnFontSize.Click += delegate { DoEditFontSize(); };
            _btnForeColor.Click += delegate { DoPickForeColor(); };

            _txtShortCaption.TextChanged += delegate
            {
                if (_updatingInputs)
                    return;
                TouchGridColumnConfig col = SelectedUsedColumn();
                if (col == null)
                    return;
                col.ShortCaption = _txtShortCaption.Text ?? "";
                SyncPreview();
            };

            _btnShortCaptionKb.Click += delegate
            {
                if (!_txtShortCaption.Enabled)
                    return;
                _keyboard.Visible = !_keyboard.Visible;
                if (_keyboard.Visible)
                    _txtShortCaption.Focus();
                PerformLayout();
            };

            _keyboard.AttachTarget(() => _txtShortCaption);
            _keyboard.CloseRequested += delegate
            {
                _keyboard.Visible = false;
                PerformLayout();
            };

            _btnColCount.Click += delegate { DoEditGridDimension(true); };
            _btnRowCount.Click += delegate { DoEditGridDimension(false); };
            _btnCellColor.Click += delegate { DoPickCellColor(); };
            _btnShowHeader.Click += delegate
            {
                _working.ShowHeader = !_working.ShowHeader;
                RefreshFormatControls();
            };

            _btnFormat.Click += delegate
            {
                _formatPanel.Visible = !_formatPanel.Visible;
                if (!_formatPanel.Visible)
                    _keyboard.Visible = false;
                RefreshFormatControls();
                PerformLayout();
            };

            _btnUpdate.Click += delegate { DoUpdate(); };
            _btnExit.Click += delegate
            {
                ResultConfig = null;
                DialogResult = DialogResult.Cancel;
                Close();
            };
        }

        private TouchGridColumnConfig SelectedUsedColumn()
        {
            return _selectedUsedIndex >= 0 && _selectedUsedIndex < _usedCols.Count
                ? _usedCols[_selectedUsedIndex]
                : null;
        }

        private void DoAddSelected()
        {
            if (_selectedUnusedIndex < 0 || _selectedUnusedIndex >= _unusedCols.Count)
                return;
            TouchGridColumnConfig col = _unusedCols[_selectedUnusedIndex];
            _unusedCols.RemoveAt(_selectedUnusedIndex);
            col.Visible = true;
            _usedCols.Add(col);

            if (_unusedCols.Count == 0)
            {
                _selectedUnusedIndex = -1;
                _selectedUsedIndex = _usedCols.Count - 1;
            }
            else if (_selectedUnusedIndex >= _unusedCols.Count)
            {
                _selectedUnusedIndex = _unusedCols.Count - 1;
            }

            RefreshColumnGrids();
            RefreshFormatControls();
        }

        private void DoRemoveSelected()
        {
            if (_selectedUsedIndex < 0 || _selectedUsedIndex >= _usedCols.Count)
                return;
            TouchGridColumnConfig col = _usedCols[_selectedUsedIndex];
            _usedCols.RemoveAt(_selectedUsedIndex);
            col.Visible = false;
            _unusedCols.Add(col);

            if (_usedCols.Count == 0)
            {
                _selectedUsedIndex = -1;
                _selectedUnusedIndex = _unusedCols.Count - 1;
            }
            else if (_selectedUsedIndex >= _usedCols.Count)
            {
                _selectedUsedIndex = _usedCols.Count - 1;
            }

            RefreshColumnGrids();
            RefreshFormatControls();
        }

        private void DoRemoveAll()
        {
            if (_usedCols.Count == 0)
                return;
            for (int i = 0; i < _usedCols.Count; i++)
            {
                _usedCols[i].Visible = false;
                _unusedCols.Add(_usedCols[i]);
            }
            _usedCols.Clear();
            _selectedUsedIndex = -1;
            _selectedUnusedIndex = _unusedCols.Count > 0 ? 0 : -1;
            RefreshColumnGrids();
            RefreshFormatControls();
        }

        private void DoMoveUsed(int delta)
        {
            int next = _selectedUsedIndex + delta;
            if (_selectedUsedIndex < 0 || next < 0 || next >= _usedCols.Count)
                return;
            TouchGridColumnConfig item = _usedCols[_selectedUsedIndex];
            _usedCols[_selectedUsedIndex] = _usedCols[next];
            _usedCols[next] = item;
            _selectedUsedIndex = next;
            RefreshColumnGrids();
            _usedGrid.EnsureItemVisible(_selectedUsedIndex);
            RefreshFormatControls();
        }

        private void SetSelectedAlign(TouchGridColumnAlign align)
        {
            TouchGridColumnConfig col = SelectedUsedColumn();
            if (col == null)
                return;
            col.Align = align;
            RefreshFormatControls();
        }

        // banh-rang.md §2: ĐẬM, NGHIÊNG đặt kiểu chữ đó (thay kiểu cũ, không tắt lại được, như gốc).
        private void SetSelectedStyle(bool bold)
        {
            TouchGridColumnConfig col = SelectedUsedColumn();
            if (col == null)
                return;
            col.Bold = bold;
            col.Italic = !bold;
            RefreshFormatControls();
        }

        private void DoEditFontSize()
        {
            TouchGridColumnConfig col = SelectedUsedColumn();
            if (col == null)
                return;
            decimal? entered = TouchNumpadDialog.Ask(this, new TouchNumpadRequest
            {
                Title = "NHẬP CỠ CHỮ",
                Subtitle = col.Caption ?? "",
                InitialValue = (decimal)Math.Round(col.FontSize),
                MinValue = 0m,
                MaxValue = (decimal)TouchGridConfig.MaxFontSize,
                AllowDecimal = false,
                DecimalPlaces = 0
            }, SuppressPopup);
            if (!entered.HasValue)
                return;
            if (entered.Value <= (decimal)TouchGridConfig.MinFontSizeExclusive)
            {
                ShowWarning("CỠ CHỮ PHẢI > 5");
                return;
            }
            col.FontSize = (float)entered.Value;
            RefreshFormatControls();
        }

        private void DoPickForeColor()
        {
            TouchGridColumnConfig col = SelectedUsedColumn();
            if (col == null)
                return;
            int? picked = TouchColorChooserDialog.Ask(this, "CHỌN MÀU CHỮ", col.ForeColorArgb, SuppressPopup);
            if (!picked.HasValue)
                return;
            col.ForeColorArgb = picked.Value;
            RefreshFormatControls();
        }

        private void DoEditGridDimension(bool editColumns)
        {
            int current = editColumns ? _working.ColumnCount : _working.RowCount;
            decimal? entered = TouchNumpadDialog.Ask(this, new TouchNumpadRequest
            {
                Title = editColumns ? "NHẬP SỐ CỘT" : "NHẬP SỐ DÒNG",
                Subtitle = "Từ 1 đến 20",
                InitialValue = current,
                MinValue = TouchGridConfig.MinDimension,
                MaxValue = TouchGridConfig.MaxDimension,
                AllowDecimal = false,
                DecimalPlaces = 0
            }, SuppressPopup);
            if (!entered.HasValue)
                return;
            int value = TouchGridConfig.ClampDimension((int)entered.Value);
            if (editColumns)
                _working.ColumnCount = value;
            else
                _working.RowCount = value;
            RefreshFormatControls();
        }

        private void DoPickCellColor()
        {
            int? picked = TouchColorChooserDialog.Ask(this, "CHỌN MÀU Ô", _working.CellBackColorArgb, SuppressPopup);
            if (!picked.HasValue)
                return;
            _working.CellBackColorArgb = picked.Value;
            RefreshFormatControls();
        }

        private void DoUpdate()
        {
            if (_usedCols.Count == 0 && _unusedCols.Count > 0)
            {
                ShowWarning("MỜI BẠN CHỌN CỘT HIỂN THỊ");
                return;
            }

            RebuildWorkingColumns();
            ResultConfig = _working.Clone();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void RebuildWorkingColumns()
        {
            _working.Columns.Clear();
            int order = 0;
            for (int i = 0; i < _usedCols.Count; i++)
            {
                _usedCols[i].Visible = true;
                _usedCols[i].Order = order++;
                _working.Columns.Add(_usedCols[i]);
            }
            for (int i = 0; i < _unusedCols.Count; i++)
            {
                _unusedCols[i].Visible = false;
                _unusedCols[i].Order = order++;
                _working.Columns.Add(_unusedCols[i]);
            }
        }

        private void RefreshColumnGrids()
        {
            _unusedGrid.SetItems(BuildColumnTiles(_unusedCols, _selectedUnusedIndex), false);
            _usedGrid.SetItems(BuildColumnTiles(_usedCols, _selectedUsedIndex), false);

            _btnAdd.Enabled = _selectedUnusedIndex >= 0 && _selectedUnusedIndex < _unusedCols.Count;
            _btnRemove.Enabled = _selectedUsedIndex >= 0 && _selectedUsedIndex < _usedCols.Count;
            _btnRemoveAll.Enabled = _usedCols.Count > 0;
            _btnMoveUp.Enabled = _selectedUsedIndex > 0 && _selectedUsedIndex < _usedCols.Count;
            _btnMoveDown.Enabled = _selectedUsedIndex >= 0 && _selectedUsedIndex < _usedCols.Count - 1;
        }

        private static List<TouchGridTile> BuildColumnTiles(List<TouchGridColumnConfig> cols, int selectedIndex)
        {
            var tiles = new List<TouchGridTile>(cols.Count);
            for (int i = 0; i < cols.Count; i++)
            {
                bool sel = i == selectedIndex;
                Color fill = sel ? TouchPalette.ChooserColSelectedBack : TouchPalette.ChooserColTileBack;
                tiles.Add(new TouchGridTile
                {
                    Tag = cols[i],
                    Title = cols[i].Caption ?? cols[i].FieldName ?? "",
                    BackColor = fill,
                    ForeColor = TouchPalette.ReadableForeColor(fill),
                    IsSelected = sel
                });
            }
            return tiles;
        }

        private void RefreshFormatControls()
        {
            TouchGridColumnConfig col = SelectedUsedColumn();
            bool hasCol = col != null;

            _btnAlignLeft.Enabled = hasCol;
            _btnAlignRight.Enabled = hasCol;
            _btnBold.Enabled = hasCol;
            _btnItalic.Enabled = hasCol;
            _btnFontSize.Enabled = hasCol;
            _btnForeColor.Enabled = hasCol;
            _txtShortCaption.Enabled = hasCol;
            _btnShortCaptionKb.Enabled = hasCol;

            if (!hasCol && _keyboard.Visible)
            {
                _keyboard.Visible = false;
                PerformLayout();
            }

            _btnAlignLeft.IsSelected = hasCol && col.Align == TouchGridColumnAlign.Left;
            _btnAlignRight.IsSelected = hasCol && col.Align == TouchGridColumnAlign.Right;
            _btnBold.IsSelected = hasCol && col.Bold;
            _btnItalic.IsSelected = hasCol && col.Italic;
            _btnAlignLeft.Invalidate();
            _btnAlignRight.Invalidate();
            _btnBold.Invalidate();
            _btnItalic.Invalidate();
            _btnFontSize.Text = hasCol
                ? ("CỠ CHỮ: " + Math.Round(col.FontSize).ToString())
                : "CỠ CHỮ: --";

            Color foreFill = hasCol && col.ForeColorArgb != 0
                ? TouchPalette.FromArgbOrFallback(col.ForeColorArgb, TouchPalette.ChooserActionBack)
                : TouchPalette.ChooserActionBack;
            _btnForeColor.FillColor = foreFill;
            _btnForeColor.ForeColor = TouchPalette.ReadableForeColor(foreFill);
            _btnForeColor.Invalidate();

            _updatingInputs = true;
            try
            {
                string nextShort = hasCol ? (col.ShortCaption ?? "") : "";
                if (!string.Equals(_txtShortCaption.Text, nextShort, StringComparison.Ordinal))
                    _txtShortCaption.Text = nextShort;
            }
            finally
            {
                _updatingInputs = false;
            }

            _btnColCount.Text = "SỐ CỘT: " + _working.ColumnCount;
            _btnRowCount.Text = "SỐ DÒNG: " + _working.RowCount;

            Color cellFill = _working.CellBackColorArgb != 0
                ? TouchPalette.FromArgbOrFallback(_working.CellBackColorArgb, TouchPalette.ChooserActionBack)
                : TouchPalette.ChooserActionBack;
            _btnCellColor.FillColor = cellFill;
            _btnCellColor.ForeColor = TouchPalette.ReadableForeColor(cellFill);
            _btnCellColor.Invalidate();

            _btnShowHeader.IsSelected = _working.ShowHeader;
            _btnShowHeader.FillColor = _working.ShowHeader
                ? TouchPalette.ChooserActiveToggleBack
                : TouchPalette.NeutralButtonBack;
            _btnShowHeader.ForeColor = TouchPalette.TextLight;
            _btnShowHeader.Invalidate();

            _btnFormat.IsSelected = _formatPanel.Visible;
            _btnFormat.Invalidate();

            SyncPreview();
        }

        private void SyncPreview()
        {
            RebuildWorkingColumns();
            _previewBox.SetPreview(_working, _sampleTile);
        }

        private void ShowWarning(string message)
        {
            LastWarningForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }
    }
}
