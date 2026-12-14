using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Cây nhóm "Thống kê mặt hàng bán" hiện ảnh nhóm (SIMAGEID) như cây Danh mục (Chiến báo 13/12/2026).
    /// Dùng ImageList của TreeView; nút không có ảnh (kể cả "Tất cả") dùng ô trống để chữ thẳng hàng.
    /// </summary>
    internal sealed partial class ItemSalesView
    {
        private const string BlankImageKey = "_blank";
        private ImageList _treeImageList;
        private bool _treeImagesDisposeHooked;

        private void ApplyGroupTreeImages(TreeNode root, Dictionary<string, ItemSalesGroupNode> byId)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ItemSalesGroupNode g in byId.Values)
                if (!string.IsNullOrEmpty(g.ImageId))
                    ids.Add(g.ImageId);

            ImageList list = null;
            if (ids.Count > 0)
            {
                int px = Math.Max(16, (int)Math.Round(18 * DeviceDpi / 96f));
                try
                {
                    foreach (ImageRecord rec in new ImageRepository(_session.DatabasePath).LoadByIds(ids))
                    {
                        if (rec.Data == null || rec.Data.Length == 0)
                            continue;
                        Bitmap thumb = ImageUtil.Thumb(rec.Data, px);
                        if (thumb == null)
                            continue;
                        if (list == null)
                        {
                            list = new ImageList { ColorDepth = ColorDepth.Depth32Bit, ImageSize = new Size(px, px) };
                            list.Images.Add(BlankImageKey, new Bitmap(px, px));
                        }
                        if (list.Images.ContainsKey(rec.Id))
                            thumb.Dispose();
                        else
                            list.Images.Add(rec.Id, thumb); // ImageList dùng ảnh gốc tới khi tạo handle: không Dispose ở đây
                    }
                }
                catch (Exception)
                {
                    // Ảnh hỏng hoặc không đọc được: cây vẫn hiện chữ như cũ.
                }
            }

            if (!_treeImagesDisposeHooked)
            {
                _treeImagesDisposeHooked = true;
                Disposed += delegate { if (_treeImageList != null) _treeImageList.Dispose(); };
            }
            ImageList old = _treeImageList;
            _treeImageList = list;
            _tree.ImageList = list;
            if (old != null)
                old.Dispose();
            if (list == null)
                return;
            SetGroupNodeImage(root, byId, list);
        }

        private static void SetGroupNodeImage(TreeNode tn, Dictionary<string, ItemSalesGroupNode> byId, ImageList list)
        {
            string id = tn.Tag as string;
            ItemSalesGroupNode g;
            string key = id != null && byId.TryGetValue(id, out g) && !string.IsNullOrEmpty(g.ImageId)
                && list.Images.ContainsKey(g.ImageId) ? g.ImageId : BlankImageKey;
            tn.ImageKey = key;
            tn.SelectedImageKey = key;
            foreach (TreeNode child in tn.Nodes)
                SetGroupNodeImage(child, byId, list);
        }
    }
}
