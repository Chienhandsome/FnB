using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Phần Trạm in / Trạm chế biến (docs/specs/tram-che-bien/giao-dien.md §2 &amp; tram-mac-dinh.md §6)
    /// của <see cref="ProductGroupEditDialog"/>: check box "Trạm in" kế thừa nhóm cha, khóa combobox + nút danh mục khi tắt,
    /// và tính giá trị TRAMID cần lưu (KHONG_IN / TRAM_MAC_DINH / null / ID trạm).
    /// </summary>
    internal sealed partial class ProductGroupEditDialog
    {
        private const string NoStationLabel = "(Theo mặc định)";

        private readonly ThemedCheckBox _chkPrintStation = new ThemedCheckBox { Text = "Trạm in", AutoSize = false, Checked = true };
        private readonly LookupCombo _station = new LookupCombo();
        private KitchenStation _inactiveAssignedStation;
        private string _initialOwnStationId = "";
        private bool _parentNoPrint;

        internal ThemedCheckBox PrintStationCheckForTest { get { return _chkPrintStation; } }
        internal LookupCombo StationComboForTest { get { return _station; } }

        private void InitStationControls(float s)
        {
            _chkPrintStation.SetBounds((int)(10 * s), (int)(134 * s), (int)(144 * s), (int)(22 * s));
            _chkPrintStation.CheckAlign = ContentAlignment.MiddleLeft;
            _chkPrintStation.TextAlign = ContentAlignment.MiddleLeft;
            _chkPrintStation.TabIndex = 4;

            _station.SetBounds((int)(156 * s), (int)(134 * s), (int)(272 * s), (int)(22 * s));
            _station.TabIndex = 5;

            Body.Controls.Add(_chkPrintStation);
            Body.Controls.Add(_station);
        }

        private string EffectiveParentId()
        {
            if (!string.IsNullOrEmpty(_row.Id))
                return (_row.ParentId ?? "").Trim();
            return (_parentId ?? "").Trim();
        }

        private bool IsParentNoPrint(string parentId)
        {
            if (string.IsNullOrWhiteSpace(parentId) || _session == null || string.IsNullOrWhiteSpace(_session.DatabasePath))
                return false;
            try
            {
                KitchenStationSnapshot snap = KitchenStationCache.GetSnapshot(_session.DatabasePath);
                return snap != null && !snap.HasError && snap.IsGroupNoPrint(parentId);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private IList<LookupItem> LoadStationLookupItems()
        {
            var items = new List<LookupItem>
            {
                new LookupItem { Id = "", Name = NoStationLabel }
            };
            var included = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                List<KitchenStation> active = _stationService.LoadActiveStations();
                for (int i = 0; i < active.Count; i++)
                {
                    items.Add(new LookupItem { Id = active[i].Id, Name = active[i].Name });
                    included.Add(active[i].Id);
                }
                if (_inactiveAssignedStation != null && !included.Contains(_inactiveAssignedStation.Id))
                {
                    // Giữ đúng trạm ngừng dùng đang gán cho chính nhóm này để tránh mất TRAMID khi sửa trường khác.
                    KitchenStation current = _stationService.LoadStation(_inactiveAssignedStation.Id);
                    if (current != null && !current.Active)
                        items.Add(new LookupItem { Id = current.Id, Name = current.Name + " (ngừng dùng)" });
                }
            }
            catch (Exception)
            {
            }
            return items;
        }

        private KitchenStation LoadInactiveStationIfAssigned(ProductGroupStationSetting setting)
        {
            if (setting == null || string.IsNullOrWhiteSpace(setting.StationId)
                || KitchenStationConstants.IsNoPrintStation(setting.StationId))
            {
                return null;
            }
            try
            {
                KitchenStation st = _stationService.LoadStation(setting.StationId.Trim());
                return st != null && !st.Active ? st : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private ProductGroupStationSetting LoadGroupSettingSafe(string groupId)
        {
            if (string.IsNullOrEmpty(groupId))
                return null;
            try
            {
                return _stationService.LoadGroupSetting(groupId);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private void BindStationSetting(ProductGroupStationSetting setting)
        {
            _initialOwnStationId = setting != null && !string.IsNullOrWhiteSpace(setting.StationId)
                ? setting.StationId.Trim()
                : "";
            _parentNoPrint = IsParentNoPrint(EffectiveParentId());

            bool ownNoPrint = KitchenStationConstants.IsNoPrintStation(_initialOwnStationId);
            bool printEnabled = !ownNoPrint && !(_initialOwnStationId.Length == 0 && _parentNoPrint);
            _chkPrintStation.Checked = printEnabled;

            string stationId = (ownNoPrint || !printEnabled) ? "" : _initialOwnStationId;
            _station.SelectId(stationId);
            if (_station.SelectedIndex < 0 && _station.Items.Count > 0)
                _station.SelectedIndex = 0;
            UpdateStationControlsEnabled();

            bool hasTax = setting != null && setting.TaxRate.HasValue;
            _chkCustomTax.Checked = hasTax;
            _numTaxRate.Value = hasTax ? Math.Max(0m, Math.Min(100m, setting.TaxRate.Value)) : 0m;
            _numTaxRate.Enabled = hasTax;
        }

        private void UpdateStationControlsEnabled()
        {
            bool enabled = _chkPrintStation.Checked;
            if (!enabled && _station.IsPopupOpen)
                _station.ClosePopup();
            _station.Enabled = enabled;
        }

        private string ResolveStationIdToSave()
        {
            return KitchenStationCache.ResolveGroupStationIdToSave(
                _initialOwnStationId,
                _parentNoPrint,
                _chkPrintStation.Checked,
                _station.SelectedId);
        }

        private void OnStationSettingSaved(string savedStationId)
        {
            _initialOwnStationId = (savedStationId ?? "").Trim();
            if (_inactiveAssignedStation != null
                && !string.Equals(_initialOwnStationId, _inactiveAssignedStation.Id, StringComparison.Ordinal))
            {
                _inactiveAssignedStation = null;
            }
            if (KitchenStationConstants.IsDefaultStation(_initialOwnStationId)
                && string.IsNullOrEmpty(_station.SelectedId))
            {
                _loading = true;
                try
                {
                    _station.SelectId(_initialOwnStationId);
                }
                finally
                {
                    _loading = false;
                }
            }
        }

        private void AttachStationCatalogLink()
        {
            Func<bool> canConfig = delegate
            {
                return _session == null || _session.IsAdmin || AppSession.Can(_session, "Cấu hình toàn hệ thống", RoleModes.View);
            };
            Func<bool> canAction = delegate
            {
                return _chkPrintStation.Checked && canConfig();
            };
            _station.CatalogLink = new LookupCatalogLink
            {
                CatalogName = "Trạm chế biến",
                CatalogKey = "TR_TRAM",
                LoadItems = LoadStationLookupItems,
                OpenAdd = delegate (IWin32Window owner)
                {
                    using (var dlg = new KitchenStationEditDialog(_session, null))
                    {
                        return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.SavedId : null;
                    }
                },
                OpenEdit = OpenEditStation,
                OpenCatalog = delegate (IWin32Window owner)
                {
                    using (var dlg = new PrinterSetupDialog(_session, PrinterSetupTab.KitchenStations))
                        dlg.ShowDialog(owner);
                },
                CanAdd = canAction(),
                CanEdit = canAction(),
                CanView = canAction(),
                CanAddEvaluator = canAction,
                CanEditEvaluator = canAction,
                CanViewEvaluator = canAction
            };
        }

        private void OpenEditStation(IWin32Window owner, string stationId)
        {
            if (string.IsNullOrWhiteSpace(stationId))
                return;
            KitchenStation station;
            try
            {
                station = _stationService.LoadStation(stationId);
            }
            catch (Exception ex)
            {
                Msg.Error(owner, "Không tải được trạm chế biến: " + UserError.Text(ex));
                return;
            }
            if (station == null)
            {
                Msg.Warning(owner, "Trạm chế biến không còn tồn tại.");
                return;
            }
            using (var dlg = new KitchenStationEditDialog(_session, station))
                dlg.ShowDialog(owner);
        }
    }
}
