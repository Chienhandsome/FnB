using System.Collections.Generic;

namespace Kazuko_FnB.Data
{
    /// <summary>Điều kiện lọc thêm của danh sách phiếu. Tên cột là hằng trong mã, giá trị luôn là tham số.</summary>
    internal static class ListFilterSql
    {
        /// <summary>Theo cây bên trái: null = không lọc, rỗng = cột chưa thiết lập.</summary>
        public static string Group(List<object> args, string column, string groupId)
        {
            if (groupId == null)
                return "";
            if (groupId.Length == 0)
                return "AND COALESCE(" + column + ", '') = '' ";
            return Equal(args, column, "@Group", groupId);
        }

        /// <summary>Bằng giá trị; giá trị rỗng thì không lọc.</summary>
        public static string Equal(List<object> args, string column, string parameter, string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";
            args.Add(parameter);
            args.Add(value);
            return "AND " + column + " = " + parameter + " ";
        }
    }
}
