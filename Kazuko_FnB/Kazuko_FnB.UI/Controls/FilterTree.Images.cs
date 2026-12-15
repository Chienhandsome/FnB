using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Ảnh (SIMAGEID) cho các mục của cây lọc, vd cây kho ở màn phiếu kho (yeu-cau-14-12-toi.md #12).
    /// Gọi sau SetItems; mục không có ảnh giữ như cũ.
    /// </summary>
    internal sealed partial class FilterTree
    {
        private readonly List<Image> _itemImages = new List<Image>();
        private bool _itemImagesHooked;

        public void SetItemImages(string databasePath, IDictionary<string, string> imageIdByItemId)
        {
            DisposeItemImages();
            if (!_itemImagesHooked)
            {
                _itemImagesHooked = true;
                Disposed += delegate { DisposeItemImages(); };
            }
            if (string.IsNullOrEmpty(databasePath) || imageIdByItemId == null || _tree.Nodes.Count == 0)
                return;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string imageId in imageIdByItemId.Values)
                if (!string.IsNullOrEmpty(imageId))
                    ids.Add(imageId);
            if (ids.Count == 0)
                return;

            var thumbs = new Dictionary<string, Image>(StringComparer.Ordinal);
            try
            {
                int px = Math.Max(16, (int)Math.Round(16 * DeviceDpi / 96f));
                foreach (ImageRecord rec in new ImageRepository(databasePath).LoadByIds(ids))
                {
                    if (rec.Data == null || rec.Data.Length == 0 || thumbs.ContainsKey(rec.Id))
                        continue;
                    Bitmap thumb = ImageUtil.Thumb(rec.Data, px);
                    if (thumb == null)
                        continue;
                    thumbs[rec.Id] = thumb;
                    _itemImages.Add(thumb);
                }
            }
            catch (Exception)
            {
                // Ảnh hỏng hoặc không đọc được: cây vẫn hiện chữ như cũ.
            }
            if (thumbs.Count == 0)
                return;
            foreach (TreeNode tn in _tree.Nodes[0].Nodes)
            {
                string id = tn.Tag as string;
                string imageId;
                Image img;
                if (!string.IsNullOrEmpty(id) && imageIdByItemId.TryGetValue(id, out imageId)
                    && !string.IsNullOrEmpty(imageId) && thumbs.TryGetValue(imageId, out img))
                    SetNodeImage(tn, img);
            }
            _tree.Invalidate();
        }

        private void DisposeItemImages()
        {
            if (_tree != null)
                foreach (TreeNode root in _tree.Nodes)
                    foreach (TreeNode tn in root.Nodes)
                        SetNodeImage(tn, null);
            foreach (Image img in _itemImages)
                img.Dispose();
            _itemImages.Clear();
        }
    }
}
