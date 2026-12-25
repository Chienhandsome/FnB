using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Trong phạm vi một lần mở hoặc chuyển tab, các lượt <see cref="DbHelper.Read{T}"/> cùng luồng, cùng CSDL dùng
    /// chung một kết nối, vì mỗi lần mở kết nối mất khoảng 7 ms. Mỗi câu đọc vẫn có transaction riêng nên luôn thấy
    /// số mới nhất; phần ghi vẫn mở kết nối riêng. Spec: docs/specs/giam-thoi-gian-nap-tab.
    /// </summary>
    public sealed class ReadScope : IDisposable
    {
        [ThreadStatic]
        private static ReadScope _current;

        private readonly string _databasePath;
        private readonly bool _owner;
        private readonly Dictionary<string, string> _tableNames = new Dictionary<string, string>(StringComparer.Ordinal);
        private FbConnection _conn;
        private bool _busy;

        private ReadScope(string databasePath, bool owner)
        {
            _databasePath = databasePath;
            _owner = owner;
        }

        /// <summary>Bắt đầu phạm vi dùng chung; gọi lồng nhau thì phạm vi ngoài cùng giữ kết nối.</summary>
        public static ReadScope Begin(string databasePath)
        {
            if (_current != null)
                return new ReadScope(databasePath, false);
            _current = new ReadScope(databasePath, true);
            return _current;
        }

        /// <summary>Phạm vi dùng được cho CSDL này; null nếu không có hoặc đang đọc dở (lượt lồng mở kết nối riêng).</summary>
        internal static ReadScope For(string databasePath)
        {
            ReadScope scope = _current;
            return scope != null && !scope._busy
                && string.Equals(scope._databasePath, databasePath, StringComparison.OrdinalIgnoreCase)
                ? scope
                : null;
        }

        internal T Run<T>(Func<FbConnection, T> work)
        {
            bool done = false;
            _busy = true;
            try
            {
                if (_conn == null)
                    _conn = KazukoConnection.Open(_databasePath);
                T result = work(_conn);
                done = true;
                return result;
            }
            finally
            {
                _busy = false;
                if (!done)
                    CloseConnection(); // lỗi thì lượt sau mở kết nối mới
            }
        }

        /// <summary>Tên bảng theo STABLEDESC.ID, chỉ nhớ trong phạm vi này (mở một màn hỏi cùng tên khoảng 10 lần).</summary>
        internal string TableName(string stableDescId, Func<string> load)
        {
            string name;
            if (!_tableNames.TryGetValue(stableDescId, out name))
            {
                name = load();
                _tableNames[stableDescId] = name;
            }
            return name;
        }

        private void CloseConnection()
        {
            FbConnection conn = _conn;
            _conn = null;
            if (conn != null)
                DbHelper.Quietly(conn.Dispose);
        }

        public void Dispose()
        {
            if (!_owner)
                return;
            if (ReferenceEquals(_current, this))
                _current = null;
            CloseConnection();
        }
    }
}
