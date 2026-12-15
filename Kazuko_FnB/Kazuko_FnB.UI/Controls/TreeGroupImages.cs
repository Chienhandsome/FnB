using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Controls
{
    /// <summary>
    /// Gắn ảnh nhóm (SIMAGEID) cho các nút cây vẽ kiểu OwnerDrawText, theo cách ItemSalesView.TreeImages.cs
    /// (yeu-cau-14-12-toi.md #12). Cây không nhóm nào có ảnh giữ nguyên như cũ (không ImageList).
    /// Nút không có ảnh dùng ô trống để chữ thẳng hàng.
    /// </summary>
    internal static class TreeGroupImages
    {
        private const string BlankKey = "_blank";

        private sealed class Holder
        {
            public ImageList List;
        }

        private static readonly ConditionalWeakTable<TreeView, Holder> Holders = new ConditionalWeakTable<TreeView, Holder>();

        /// <param name="imageIdOf">Tag của nút → SIMAGEID (null nếu không có).</param>
        public static void Apply(TreeView tree, string databasePath, Func<object, string> imageIdOf)
        {
            if (tree == null || imageIdOf == null)
                return;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Collect(tree.Nodes, imageIdOf, ids);

            ImageList list = ids.Count > 0 && !string.IsNullOrEmpty(databasePath)
                ? BuildList(ids, databasePath, Math.Max(16, (int)Math.Round(18 * tree.DeviceDpi / 96f)))
                : null;

            Holder h;
            if (!Holders.TryGetValue(tree, out h))
            {
                h = new Holder();
                Holders.Add(tree, h);
                Holder captured = h;
                tree.Disposed += delegate
                {
                    if (captured.List != null)
                        captured.List.Dispose();
                    captured.List = null;
                };
            }
            ImageList old = h.List;
            h.List = list;
            tree.ImageList = list;
            if (old != null)
                old.Dispose();
            if (list != null)
                SetKeys(tree.Nodes, imageIdOf, list);
        }

        private static ImageList BuildList(HashSet<string> ids, string databasePath, int px)
        {
            ImageList list = null;
            try
            {
                foreach (ImageRecord rec in new ImageRepository(databasePath).LoadByIds(ids))
                {
                    if (rec.Data == null || rec.Data.Length == 0)
                        continue;
                    Bitmap thumb = ImageUtil.Thumb(rec.Data, px);
                    if (thumb == null)
                        continue;
                    if (list == null)
                    {
                        list = new ImageList { ColorDepth = ColorDepth.Depth32Bit, ImageSize = new Size(px, px) };
                        list.Images.Add(BlankKey, new Bitmap(px, px));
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
            return list;
        }

        private static void Collect(TreeNodeCollection nodes, Func<object, string> imageIdOf, HashSet<string> ids)
        {
            foreach (TreeNode tn in nodes)
            {
                string id = imageIdOf(tn.Tag);
                if (!string.IsNullOrEmpty(id))
                    ids.Add(id);
                Collect(tn.Nodes, imageIdOf, ids);
            }
        }

        private static void SetKeys(TreeNodeCollection nodes, Func<object, string> imageIdOf, ImageList list)
        {
            foreach (TreeNode tn in nodes)
            {
                string id = imageIdOf(tn.Tag);
                string key = !string.IsNullOrEmpty(id) && list.Images.ContainsKey(id) ? id : BlankKey;
                tn.ImageKey = key;
                tn.SelectedImageKey = key;
                SetKeys(tn.Nodes, imageIdOf, list);
            }
        }
    }
}
