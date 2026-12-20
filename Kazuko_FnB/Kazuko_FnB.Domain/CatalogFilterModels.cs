using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Kiểu ô lọc ở màn danh mục (spec docs/specs/bo-loc-danh-muc/nghiep-vu.md §2).</summary>
    public enum CatalogFilterKind
    {
        Text,
        Choice,
        Flag,
        Date
    }

    /// <summary>Một cột đưa được vào bộ lọc (của bảng chính hoặc bảng con định lượng).</summary>
    public sealed class CatalogFilterColumn
    {
        public string ColId { get; set; }
        public string TableName { get; set; }
        public string ColumnName { get; set; }
        public string Caption { get; set; }
        public string TableCaption { get; set; }
        public CatalogFilterKind Kind { get; set; }
        public string RefTable { get; set; }
        public bool IsChild { get; set; }
        /// <summary>Tiêu chí của riêng màn (Kho, Tồn đến ngày...), không phải cột CSDL: không đưa vào câu truy vấn.</summary>
        public bool IsBuiltIn { get; set; }

        /// <summary>Tên ghi vào XML của app gốc: cột bảng con có tiền tố tên bảng.</summary>
        public string Key
        {
            get { return IsChild ? TableName + "." + ColumnName : ColumnName; }
        }

        public string DisplayName
        {
            get { return Caption + " (" + TableCaption + ")"; }
        }
    }

    /// <summary>Một ô lọc đang dùng, đúng thứ tự trong STABLEDESC.FILTERCONFIG.</summary>
    public sealed class CatalogFilterItem
    {
        public string ColId { get; set; }
        public string Key { get; set; }
        public string DefaultValue { get; set; }
    }

    /// <summary>Một mục của ô chọn.</summary>
    public sealed class CatalogFilterChoice
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string ParentId { get; set; }
        public int Depth { get; set; }

        public override string ToString()
        {
            return new string(' ', Depth * 3) + (Name ?? "");
        }
    }

    /// <summary>Điều kiện của một ô lọc đang có giá trị.</summary>
    public sealed class CatalogFilterCriterion
    {
        public CatalogFilterColumn Column { get; set; }
        /// <summary>Chuỗi đã bỏ dấu, chữ thường (ô chữ).</summary>
        public string Term { get; set; }
        /// <summary>Id được chọn cùng mọi id con (ô chọn).</summary>
        public HashSet<string> Ids { get; set; }
        public bool? Flag { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
    }

    /// <summary>Cấu hình bộ lọc của một danh mục.</summary>
    public sealed class CatalogFilterSetup
    {
        public CatalogFilterSetup()
        {
            Columns = new List<CatalogFilterColumn>();
            Items = new List<CatalogFilterItem>();
            Choices = new Dictionary<string, List<CatalogFilterChoice>>(StringComparer.OrdinalIgnoreCase);
        }

        public string StableDescId { get; set; }
        public string TableName { get; set; }
        public string TableCaption { get; set; }
        public string Xml { get; set; }
        /// <summary>Cấu hình nằm ở SFORM (màn danh sách chứng từ); null = nằm ở STABLEDESC.</summary>
        public string FormName { get; set; }
        public string FormId { get; set; }
        /// <summary>Mọi cột lọc được.</summary>
        public List<CatalogFilterColumn> Columns { get; private set; }
        /// <summary>Ô đang dùng mà bản này hỗ trợ.</summary>
        public List<CatalogFilterItem> Items { get; private set; }
        /// <summary>Mục chọn theo tên bảng tham chiếu.</summary>
        public Dictionary<string, List<CatalogFilterChoice>> Choices { get; private set; }

        public CatalogFilterColumn Find(string colId)
        {
            foreach (CatalogFilterColumn c in Columns)
                if (string.Equals(c.ColId, colId, StringComparison.OrdinalIgnoreCase))
                    return c;
            return null;
        }
    }

    /// <summary>Giá trị các cột lọc: theo id bản ghi (bảng chính) và các dòng con của nó.</summary>
    public sealed class CatalogFilterData
    {
        public CatalogFilterData()
        {
            Rows = new Dictionary<string, Dictionary<string, object>>(StringComparer.OrdinalIgnoreCase);
            ChildRows = new Dictionary<string, List<Dictionary<string, object>>>(StringComparer.OrdinalIgnoreCase);
        }

        public Dictionary<string, Dictionary<string, object>> Rows { get; private set; }
        public Dictionary<string, List<Dictionary<string, object>>> ChildRows { get; private set; }
    }
}
