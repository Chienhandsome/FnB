using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Cây nhóm của danh mục hiện ảnh nhóm (cột SIMAGEID chọn ở ô "Ảnh" của hộp nhóm), như "Chưa thiết lập" có icon.
    /// Nhóm không có ảnh giữ như cũ (chỉ chữ).
    /// </summary>
    internal sealed partial class CatalogView
    {
        private readonly List<Image> _treeImages = new List<Image>();

        private void ApplyTreeNodeImages(TreeNode root)
        {
            DisposeTreeImages();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (CatalogNode n in _nodes.Values)
                if (!string.IsNullOrEmpty(n.ImageId))
                    ids.Add(n.ImageId);
            if (ids.Count == 0)
                return;

            var thumbs = new Dictionary<string, Image>(StringComparer.Ordinal);
            try
            {
                int px = Math.Max(16, (int)Math.Round(16 * DeviceDpi / 96f));
                foreach (ImageRecord rec in new ImageRepository(_databasePath).LoadByIds(ids))
                {
                    if (rec.Data == null || rec.Data.Length == 0 || thumbs.ContainsKey(rec.Id))
                        continue;
                    Bitmap thumb = ImageUtil.Thumb(rec.Data, px);
                    if (thumb == null)
                        continue;
                    thumbs[rec.Id] = thumb;
                    _treeImages.Add(thumb);
                }
            }
            catch (Exception)
            {
                // Ảnh hỏng hoặc không đọc được: cây vẫn hiện chữ như cũ.
            }
            if (thumbs.Count > 0)
                SetNodeImages(root.Nodes, thumbs);
        }

        private void SetNodeImages(TreeNodeCollection nodes, Dictionary<string, Image> thumbs)
        {
            foreach (TreeNode tn in nodes)
            {
                string id = tn.Tag as string;
                CatalogNode cn;
                Image img;
                if (id != null && _nodes.TryGetValue(id, out cn) && !string.IsNullOrEmpty(cn.ImageId)
                    && thumbs.TryGetValue(cn.ImageId, out img))
                    FilterTree.SetNodeImage(tn, img);
                SetNodeImages(tn.Nodes, thumbs);
            }
        }

        private void DisposeTreeImages()
        {
            foreach (Image img in _treeImages)
                img.Dispose();
            _treeImages.Clear();
        }
    }
}
