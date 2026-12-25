using System;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Máy này là máy con của máy chủ nào. Đường dẫn CSDL luôn ghi theo tên máy chủ; địa chỉ thật để nối
    /// (<see cref="Address"/>) đổi được khi máy chủ đổi IP mà không phải mở lại màn hình.
    /// </summary>
    public sealed class ServerLink
    {
        private volatile string _address;

        public ServerLink(string machineName, string address, int port, string database, string password, string clientId)
        {
            MachineName = machineName;
            _address = address;
            Port = port;
            Database = database;
            Password = password;
            ClientId = clientId;
        }

        public string MachineName { get; private set; }
        public int Port { get; private set; }
        public string Database { get; private set; }
        public string Password { get; private set; }
        public string ClientId { get; private set; }

        public string Address
        {
            get { return _address; }
            set { _address = value; }
        }

        public string DatabasePath
        {
            get { return DataLocation.ForServer(MachineName, Port, Database).ToString(); }
        }

        public ServerLink WithDatabase(string database)
        {
            return new ServerLink(MachineName, Address, Port, database, Password, ClientId);
        }

        public bool Covers(DataLocation place)
        {
            return place.IsRemote && place.Port == Port
                && string.Equals(place.Host, MachineName, StringComparison.OrdinalIgnoreCase);
        }
    }
}
