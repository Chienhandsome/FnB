using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Radio thứ 5 "Khác" + ô chọn loại mặt hàng ngoài 0..3 (spec docs/specs/loai-mat-hang-khac.md §2):
    /// danh sách = dòng trống đầu + DLOAIMATHANG STATUS = 30 có ID khác '0','1','2','3' (có icon từ SIMAGE),
    /// gắn thanh chân Thêm / Tải / Danh mục qua <see cref="CatalogLinks.ProductTypes"/>.
    /// Khác + ô trống cho lưu, ghi DLOAIMATHANGID = '' như app gốc.
    /// </summary>
    internal sealed partial class ProductEditDialog
    {
        private readonly RadioButton _rOther = new ThemedRadioButton { Text = "Khác" };
        private readonly LookupCombo _otherType = new LookupCombo();
        private readonly Dictionary<string, Image> _typeIcons = new Dictionary<string, Image>(StringComparer.Ordinal);

        internal RadioButton BrewRadioForTest { get { return _rBrew; } }
        internal RadioButton DualRadioForTest { get { return _rDual; } }
        internal RadioButton MaterialRadioForTest { get { return _rMaterial; } }
        internal RadioButton OpenRadioForTest { get { return _rOpen; } }
        internal RadioButton OtherRadioForTest { get { return _rOther; } }
        internal LookupCombo OtherTypeComboForTest { get { return _otherType; } }
        internal TextBox CodeBoxForTest { get { return _code; } }
        internal TextBox NameBoxForTest { get { return _name; } }
        internal LookupCombo UnitComboForTest { get { return _unit; } }
        internal TabPage InfoTabForTest { get { return _tabInfo; } }

        private static bool IsPrimaryRadioType(string typeId)
        {
            return typeId == ProductTypeIds.Dual
                || typeId == ProductTypeIds.Brew
                || typeId == ProductTypeIds.Material
                || typeId == ProductTypeIds.Open;
        }

        private void HookTypeOtherEvents()
        {
            foreach (RadioButton r in new[] { _rBrew, _rDual, _rMaterial, _rOpen })
            {
                r.CheckedChanged += delegate
                {
                    if (r.Checked)
                    {
                        _otherType.Visible = false;
                        OnDirtyChanged();
                    }
                };
            }
            _rOther.CheckedChanged += delegate
            {
                _otherType.Visible = _rOther.Checked;
                if (_rOther.Checked && _otherType.SelectedIndex < 0 && _otherType.Items.Count > 0)
                    _otherType.SelectedIndex = 0;
                OnDirtyChanged();
            };
            _otherType.SelectedIndexChanged += delegate { OnDirtyChanged(); };
        }

        private void AttachOtherTypeCatalogLink()
        {
            _otherType.ItemIconResolver = GetOtherTypeIcon;
            _otherType.CatalogLink = CatalogLinks.ProductTypes(_session, LoadOtherTypeLookupItems);
        }

        private void LoadProductTypes()
        {
            _otherType.SetItems(LoadOtherTypeLookupItems());
        }

        private IList<LookupItem> LoadOtherTypeLookupItems()
        {
            _types = _repo.LoadTypes();
            ReloadTypeIcons();
            var items = new List<LookupItem>();
            items.Add(new LookupItem { Id = "", Name = "" });
            foreach (ProductTypeInfo t in _types)
            {
                if (!IsPrimaryRadioType(t.Id))
                    items.Add(new LookupItem { Id = t.Id, Name = t.Name });
            }
            return items;
        }

        private void ReloadTypeIcons()
        {
            DisposeTypeOtherResources();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ProductTypeInfo t in _types)
                if (!IsPrimaryRadioType(t.Id) && !string.IsNullOrEmpty(t.ImageId))
                    ids.Add(t.ImageId);
            if (ids.Count == 0)
                return;
            try
            {
                int px = Math.Max(16, (int)Math.Round(16 * Dpi));
                var byImageId = new Dictionary<string, Image>(StringComparer.Ordinal);
                foreach (ImageRecord rec in new ImageRepository(_databasePath).LoadByIds(ids))
                {
                    if (rec.Data == null || rec.Data.Length == 0 || byImageId.ContainsKey(rec.Id))
                        continue;
                    Bitmap thumb = ImageUtil.Thumb(rec.Data, px);
                    if (thumb != null)
                        byImageId[rec.Id] = thumb;
                }
                foreach (ProductTypeInfo t in _types)
                {
                    Image img;
                    if (!IsPrimaryRadioType(t.Id) && !string.IsNullOrEmpty(t.ImageId) && byImageId.TryGetValue(t.ImageId, out img))
                        _typeIcons[t.Id] = img;
                }
                // Ảnh chưa gắn vào _typeIcons (nếu có) thì giải phóng ngay.
                foreach (KeyValuePair<string, Image> kv in byImageId)
                {
                    bool used = false;
                    foreach (Image v in _typeIcons.Values)
                        if (ReferenceEquals(v, kv.Value))
                        {
                            used = true;
                            break;
                        }
                    if (!used)
                        kv.Value.Dispose();
                }
            }
            catch (Exception)
            {
                // Ảnh lỗi hoặc không đọc được: danh sách vẫn hiện chữ bình thường.
            }
        }

        private Image GetOtherTypeIcon(LookupItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.Id))
                return null;
            Image img;
            return _typeIcons.TryGetValue(item.Id, out img) ? img : null;
        }

        /// <summary>
        /// Chọn radio theo loại: 0..3 tick 4 radio chính và ẩn ô chọn; loại khác (4..7 và loại tự thêm)
        /// tick radio "Khác", hiện ô chọn và chọn đúng loại.
        /// </summary>
        private void SetTypeRadios(string typeId)
        {
            _rBrew.Checked = typeId == ProductRules.TypeBrew;
            _rDual.Checked = typeId == ProductRules.TypeDual;
            _rMaterial.Checked = typeId == ProductRules.TypeMaterial;
            _rOpen.Checked = typeId == ProductRules.TypeOpen;
            if (IsPrimaryRadioType(typeId))
            {
                _rOther.Checked = false;
                _otherType.Visible = false;
            }
            else
            {
                _rOther.Checked = true;
                _otherType.Visible = true;
                _otherType.SelectId(typeId ?? "");
            }
        }

        private string SelectedTypeId()
        {
            if (_rBrew.Checked)
                return ProductRules.TypeBrew;
            if (_rDual.Checked)
                return ProductRules.TypeDual;
            if (_rMaterial.Checked)
                return ProductRules.TypeMaterial;
            if (_rOpen.Checked)
                return ProductRules.TypeOpen;
            if (_rOther.Checked)
                return _otherType.SelectedId ?? "";
            return _row.TypeId ?? "";
        }

        private void ApplyTypeOtherReadOnly(bool readOnly)
        {
            if (!readOnly)
                return;
            _rOther.Enabled = false;
            _otherType.Enabled = false;
            _otherType.ReadOnly = true;
        }

        private void DisposeTypeOtherResources()
        {
            var disposed = new HashSet<Image>();
            foreach (Image img in _typeIcons.Values)
            {
                if (img != null && disposed.Add(img))
                    img.Dispose();
            }
            _typeIcons.Clear();
        }
    }
}
