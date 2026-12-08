using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Dữ liệu của tab Báo cáo (docs/specs/tab-bao-cao/nghiep-vu.md §1–§4), dựng từ cây menu Báo cáo đã lọc quyền
    /// (<see cref="ReportMenuTreeBuilder"/>: báo cáo không có quyền và nhóm rỗng đã bị bỏ). Không đụng DB.
    /// </summary>
    internal sealed class ReportBrowserIndex
    {
        private readonly List<MenuNode> _folders = new List<MenuNode>();
        private readonly List<MenuNode> _reports = new List<MenuNode>();
        private readonly List<MenuNode> _favorites = new List<MenuNode>();
        private readonly List<string> _folded = new List<string>();

        public ReportBrowserIndex(MenuNode reportRoot, ICollection<string> favoriteIds)
        {
            if (reportRoot == null)
                return;
            foreach (MenuNode c in reportRoot.Children)
                if (IsFolder(c))
                    _folders.Add(c);
            CollectReports(reportRoot);
            foreach (MenuNode r in _reports)
            {
                _folded.Add(CatalogRepository.Fold(r.Title));
                if (favoriteIds != null && favoriteIds.Contains(r.ReportId))
                    _favorites.Add(r);
            }
        }

        /// <summary>Nhóm gốc (thư mục) theo thứ tự cây.</summary>
        public IList<MenuNode> RootFolders { get { return _folders; } }

        /// <summary>Mọi báo cáo thấy được, theo thứ tự duyệt cây chiều sâu.</summary>
        public IList<MenuNode> AllReports { get { return _reports; } }

        /// <summary>Báo cáo thường dùng (THUONGDUNG = 30) thấy được, theo thứ tự cây.</summary>
        public IList<MenuNode> Favorites { get { return _favorites; } }

        public static bool IsFolder(MenuNode n)
        {
            return n != null && !n.IsSeparator && string.IsNullOrEmpty(n.ReportId);
        }

        public static bool IsReport(MenuNode n)
        {
            return n != null && !n.IsSeparator && !string.IsNullOrEmpty(n.ReportId);
        }

        /// <summary>Thư mục con trực tiếp (cho cây chỉ có thư mục).</summary>
        public static List<MenuNode> SubFolders(MenuNode folder)
        {
            var list = new List<MenuNode>();
            if (folder != null)
                foreach (MenuNode c in folder.Children)
                    if (IsFolder(c))
                        list.Add(c);
            return list;
        }

        /// <summary>Báo cáo nằm trực tiếp trong thư mục (không gồm báo cáo của thư mục con).</summary>
        public static List<MenuNode> DirectReports(MenuNode folder)
        {
            var list = new List<MenuNode>();
            if (folder != null)
                foreach (MenuNode c in folder.Children)
                    if (IsReport(c))
                        list.Add(c);
            return list;
        }

        /// <summary>Tìm theo tên: chứa chuỗi, không phân biệt hoa thường và dấu (đ = d). Rỗng: tất cả.</summary>
        public List<MenuNode> Search(string text)
        {
            string key = CatalogRepository.Fold((text ?? "").Trim());
            var list = new List<MenuNode>();
            for (int i = 0; i < _reports.Count; i++)
            {
                if (key.Length == 0 || _folded[i].IndexOf(key, StringComparison.Ordinal) >= 0)
                    list.Add(_reports[i]);
            }
            return list;
        }

        private void CollectReports(MenuNode n)
        {
            foreach (MenuNode c in n.Children)
            {
                if (IsReport(c))
                    _reports.Add(c);
                else if (IsFolder(c))
                    CollectReports(c);
            }
        }
    }
}
