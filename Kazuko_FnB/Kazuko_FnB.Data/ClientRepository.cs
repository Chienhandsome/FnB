using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Đọc, ghi danh sách máy con và thiết lập dùng chung (_MAYCON.FDB). Tệp phải có sẵn.</summary>
    public sealed class ClientRepository
    {
        /// <summary>Máy chủ làm mới cờ bảo trì liên tục; cờ cũ hơn chừng này là do máy chủ tắt giữa chừng, bỏ qua.</summary>
        private const int PauseValidSeconds = 60;

        private readonly string _path;

        public ClientRepository(string databasePath)
        {
            _path = ClientStore.PathFor(databasePath);
        }

        public List<ClientMachine> LoadMachines()
        {
            using (FbConnection conn = KazukoConnection.Open(_path))
                return ReadMachines(DbHelper.Table(conn, null, "SELECT * FROM MC_MAYCON ORDER BY GIOGHEP, ID"));
        }

        public ClientMachine FindByMachineName(string machineName)
        {
            return LoadMachines().Find(m => string.Equals(m.MachineName, machineName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Ghép mới, hoặc ghép lại máy đã có (kể cả máy từng bị gỡ). Ghép lại máy đang dùng thì giữ thứ tự cũ: key hết chỗ thì
        /// máy ghép sau cùng bị chặn trước.
        /// </summary>
        public void Pair(string id, string machineName, string version)
        {
            Write((conn, tx) =>
            {
                if (DbHelper.Exec(conn, tx, "UPDATE MC_MAYCON SET TENMAY = @T, PHIENBAN = @V, "
                    + "GIOGHEP = CASE WHEN BIGO = 0 THEN GIOGHEP ELSE CURRENT_TIMESTAMP END, LANCUOI = CURRENT_TIMESTAMP, BIGO = 0 WHERE ID = @I", "@T", machineName, "@V", version, "@I", id) == 0)
                    DbHelper.Exec(conn, tx, "INSERT INTO MC_MAYCON (ID, TENMAY, TENHIEN, GIOGHEP, LANCUOI, PHIENBAN, BIGO) "
                        + "VALUES (@I, @T, @H, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, @V, 0)",
                        "@I", id, "@T", machineName, "@H", machineName, "@V", version);
            });
        }

        public void Rename(string id, string displayName)
        {
            Write((conn, tx) => DbHelper.Exec(conn, tx, "UPDATE MC_MAYCON SET TENHIEN = @T WHERE ID = @I", "@T", displayName, "@I", id));
        }

        public void Remove(string id)
        {
            Write((conn, tx) => DbHelper.Exec(conn, tx, "UPDATE MC_MAYCON SET BIGO = 1 WHERE ID = @I", "@I", id));
        }

        public void ReplaceMachines(IList<ClientMachine> machines)
        {
            Write((conn, tx) =>
            {
                DbHelper.Exec(conn, tx, "DELETE FROM MC_MAYCON");
                foreach (ClientMachine m in machines)
                    DbHelper.Exec(conn, tx, "INSERT INTO MC_MAYCON (ID, TENMAY, TENHIEN, GIOGHEP, LANCUOI, PHIENBAN, BIGO) "
                        + "VALUES (@I, @T, @H, @G, @L, @V, @B)",
                        "@I", m.Id, "@T", m.MachineName, "@H", m.DisplayName, "@G", m.PairedAt, "@L", m.LastSeen,
                        "@V", m.Version, "@B", m.Removed ? 1 : 0);
            });
        }

        public string GetSetting(string name)
        {
            using (FbConnection conn = KazukoConnection.Open(_path))
                return DbHelper.Scalar(conn, null, "SELECT GIATRI FROM MC_THIETLAP WHERE TEN = @T", "@T", name) as string;
        }

        public void SetSetting(string name, string value)
        {
            Write((conn, tx) => DbHelper.Exec(conn, tx, "UPDATE OR INSERT INTO MC_THIETLAP (TEN, GIATRI, GIO) "
                + "VALUES (@T, @G, CURRENT_TIMESTAMP) MATCHING (TEN)", "@T", name, "@G", value));
        }

        public void DeleteSetting(string name)
        {
            Write((conn, tx) => DbHelper.Exec(conn, tx, "DELETE FROM MC_THIETLAP WHERE TEN = @T", "@T", name));
        }

        /// <summary>Máy con hỏi máy chủ. <paramref name="touch"/>: ghi "lần cuối thấy" và phiên bản của máy này.</summary>
        public SharedShopState ReadState(string clientId, string clientVersion, bool touch)
        {
            using (FbConnection conn = KazukoConnection.Open(_path))
            {
                if (touch)
                    Touch(conn, clientId, clientVersion);
                var state = new SharedShopState
                {
                    ServerNow = Convert.ToDateTime(DbHelper.Scalar(conn, null, "SELECT CURRENT_TIMESTAMP FROM RDB$DATABASE")),
                    ServerVersion = "",
                    Database = "",
                    License = ""
                };
                foreach (DataRow r in DbHelper.Table(conn, null, "SELECT TEN, GIATRI, GIO FROM MC_THIETLAP WHERE TEN IN ('"
                    + SharedSettingNames.Version + "', '" + SharedSettingNames.Database + "', '" + SharedSettingNames.Paused
                    + "', '" + SharedSettingNames.License + "')").Rows)
                {
                    string value = DbHelper.Str(r[1]);
                    switch (DbHelper.Str(r[0]))
                    {
                        case SharedSettingNames.Version: state.ServerVersion = value; break;
                        case SharedSettingNames.Database: state.Database = value; break;
                        case SharedSettingNames.License: state.License = value; break;
                        default:
                            state.Paused = (state.ServerNow - Convert.ToDateTime(r[2])).TotalSeconds < PauseValidSeconds;
                            break;
                    }
                }
                List<ClientMachine> machines = ReadMachines(DbHelper.Table(conn, null, "SELECT * FROM MC_MAYCON ORDER BY GIOGHEP, ID"));
                int me = machines.FindIndex(m => m.Id == clientId);
                if (me >= 0)
                {
                    state.Me = machines[me];
                    state.PairedBefore = machines.GetRange(0, me).FindAll(m => !m.Removed).Count;
                }
                return state;
            }
        }

        private static void Touch(FbConnection conn, string clientId, string clientVersion)
        {
            using (FbTransaction tx = DbHelper.BeginWrite(conn))
                try
                {
                    DbHelper.Exec(conn, tx, "UPDATE MC_MAYCON SET LANCUOI = CURRENT_TIMESTAMP, PHIENBAN = @V WHERE ID = @I AND BIGO = 0",
                        "@V", clientVersion, "@I", clientId);
                    DbHelper.Commit(conn, tx);
                }
                catch (DataAccessException)
                {
                    // Bản desktop và bản cảm ứng trên cùng một máy ghi cùng lúc: bản kia đã ghi "lần cuối thấy" rồi.
                }
        }

        private void Write(Action<FbConnection, FbTransaction> work)
        {
            DbHelper.InTransaction(_path, work);
        }

        private static List<ClientMachine> ReadMachines(DataTable table)
        {
            var list = new List<ClientMachine>();
            foreach (DataRow r in table.Rows)
                list.Add(new ClientMachine
                {
                    Id = DbHelper.Str(r["ID"]),
                    MachineName = DbHelper.Str(r["TENMAY"]),
                    DisplayName = DbHelper.Str(r["TENHIEN"]),
                    PairedAt = Convert.ToDateTime(r["GIOGHEP"]),
                    LastSeen = r["LANCUOI"] is DBNull ? (DateTime?)null : Convert.ToDateTime(r["LANCUOI"]),
                    Version = DbHelper.Str(r["PHIENBAN"]),
                    Removed = DbHelper.Int(r["BIGO"]) != 0
                });
            return list;
        }
    }
}
