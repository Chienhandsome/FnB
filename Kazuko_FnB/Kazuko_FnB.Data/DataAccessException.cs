using System;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Lỗi truy cập dữ liệu do lớp Data ném ra. Bọc FbException để UI/Services không phải bắt kiểu Firebird.
    /// Message là câu cho người dùng (UserError); lỗi gốc nằm ở InnerException.
    /// </summary>
    public class DataAccessException : Exception
    {
        public DataAccessException(string message, Exception inner)
            : base(message, inner)
        {
        }

        public static DataAccessException From(Exception ex)
        {
            if (!DbHelper.IsConnectionLost(ex))
                return new DataAccessException(UserError.Text(ex), ex);
            UserError.WriteLog(ex);
            return new DataAccessException(UserError.ServerUnreachable, ex);
        }
    }
}
