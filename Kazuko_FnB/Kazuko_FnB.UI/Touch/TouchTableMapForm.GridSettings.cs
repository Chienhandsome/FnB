using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Phần nút bánh răng "Thiết lập cột hiển thị" (banh-rang.md) cho 2 lưới của TouchTableMapForm:
    /// Khu vực (touch.area) và Bàn (touch.table).
    /// </summary>
    internal sealed partial class TouchTableMapForm
    {
        private void InitGridSettings()
        {
            _areaGrid.ShowSettingsButton = true;
            _tableGrid.ShowSettingsButton = true;

            _areaGrid.SettingsRequested += delegate
            {
                OpenGridSettings(
                    _areaGrid,
                    "Khu vực",
                    TouchGridDefaults.KeyArea,
                    TouchGridDefaults.CreateAreaDefault(),
                    BuildAreaSampleTile());
            };

            _tableGrid.SettingsRequested += delegate
            {
                OpenGridSettings(
                    _tableGrid,
                    "Bàn",
                    TouchGridDefaults.KeyTable,
                    TouchGridDefaults.CreateTableDefault(),
                    BuildTableSampleTile());
            };

            ApplySavedGridConfig(_areaGrid, TouchGridDefaults.KeyArea, TouchGridDefaults.CreateAreaDefault());
            ApplySavedGridConfig(_tableGrid, TouchGridDefaults.KeyTable, TouchGridDefaults.CreateTableDefault());
        }

        private static void ApplySavedGridConfig(TouchPagedGrid grid, string key, TouchGridConfig defaultTemplate)
        {
            TouchGridConfig saved = TouchGridSettingsStore.Load(key, defaultTemplate);
            if (saved != null)
                grid.ApplyGridConfig(saved);
        }

        private void OpenGridSettings(
            TouchPagedGrid grid,
            string gridTitle,
            string gridKey,
            TouchGridConfig defaultTemplate,
            TouchGridTile sampleTile)
        {
            TouchGridConfig current = grid.GridConfig != null ? grid.GridConfig.Clone() : defaultTemplate.Clone();
            current.GridKey = gridKey;

            StopAutoRefresh();
            try
            {
                TouchGridConfig updated = TouchColumnChooserForm.Ask(this, gridTitle, current, sampleTile, SuppressPopup);
                if (updated == null)
                    return;
                updated.GridKey = gridKey;
                try
                {
                    TouchGridSettingsStore.Save(updated);
                }
                catch (IOException ex)
                {
                    ShowWarning("Không lưu được thiết lập lưới: " + UserError.Text(ex));
                }
                catch (UnauthorizedAccessException ex)
                {
                    ShowWarning("Không lưu được thiết lập lưới: " + UserError.Text(ex));
                }
                grid.ApplyGridConfig(updated);
            }
            finally
            {
                StartAutoRefresh();
            }
        }

        private static TouchGridTile BuildAreaTile(ServiceAreaInfo area, string selectedAreaId)
        {
            bool hasDataColor = TouchPalette.HasDataColor(area.ColorArgb);
            Color fill = TouchPalette.ResolveDataColor(area.ColorArgb, TouchPalette.DefaultAreaBack);
            string name = area.Name ?? "";
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldName] = name;
            return new TouchGridTile
            {
                Tag = area,
                Title = name,
                BackColor = fill,
                ForeColor = TouchPalette.ReadableForeColor(fill),
                IsSelected = string.Equals(area.Id, selectedAreaId, StringComparison.Ordinal),
                PreserveBackColor = hasDataColor,
                ColumnValues = values
            };
        }

        private static TouchGridTile BuildTableTile(ServiceTableInfo tb)
        {
            Color fill = TouchPalette.ResolveTableBackColor(tb.Status);
            string name = tb.Name ?? "";
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldName] = name;
            return new TouchGridTile
            {
                Tag = tb,
                Title = name,
                BackColor = fill,
                ForeColor = TouchPalette.ReadableForeColor(fill),
                PreserveBackColor = tb.Status == TableStatus.InUse || tb.Status == TableStatus.TempPrinted,
                ColumnValues = values
            };
        }

        private TouchGridTile BuildAreaSampleTile()
        {
            string sampleName = _areas.Count > 0 && !string.IsNullOrEmpty(_areas[0].Name) ? _areas[0].Name : "Tầng 1";
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldName] = sampleName;
            return new TouchGridTile
            {
                Title = sampleName,
                BackColor = TouchPalette.DefaultAreaBack,
                ForeColor = TouchPalette.ReadableForeColor(TouchPalette.DefaultAreaBack),
                ColumnValues = values
            };
        }

        private TouchGridTile BuildTableSampleTile()
        {
            string sampleName = _visibleTables.Count > 0 && !string.IsNullOrEmpty(_visibleTables[0].Name)
                ? _visibleTables[0].Name
                : "Bàn 01";
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldName] = sampleName;
            return new TouchGridTile
            {
                Title = sampleName,
                BackColor = TouchPalette.TableEmptyBack,
                ForeColor = TouchPalette.ReadableForeColor(TouchPalette.TableEmptyBack),
                ColumnValues = values
            };
        }
    }
}
