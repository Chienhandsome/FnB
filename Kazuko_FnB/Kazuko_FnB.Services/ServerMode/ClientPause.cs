using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>
    /// Ngắt hết máy con trong lúc máy chủ phục hồi, xóa dữ liệu hoặc nâng cấp (nghiep-vu.md §7): báo cho máy con rời đi,
    /// chờ, máy nào còn lại thì ngắt. Dispose thì cho nối lại. Quán không có máy con thì không làm gì.
    /// </summary>
    public sealed class ClientPause : IDisposable
    {
        private const int LeaveWaitMs = 25000;  // máy con hỏi máy chủ mỗi 10 giây
        private const int CutWaitMs = 15000;
        private const int RenewMs = 15000;

        private readonly ClientRepository _repo;
        private readonly Timer _renew;

        private ClientPause(ClientRepository repo)
        {
            _repo = repo;
            if (repo == null)
                return;
            repo.SetSetting(SharedSettingNames.Paused, "1");
            _renew = new Timer(delegate { Renew(); }, null, RenewMs, RenewMs);
        }

        /// <summary>Ném <see cref="DataAccessException"/> khi không ngắt được: nơi gọi phải dừng, chưa đổi dữ liệu.</summary>
        public static ClientPause Begin(string databasePath, Action<string> progress = null)
        {
            List<ClientMachine> machines = KazukoConnection.IsServed(databasePath) ? ClientRegistry.Load() : new List<ClientMachine>();
            string active = machines.Count == 0 ? null : ClientRegistry.ActiveDatabase();
            if (active == null || !DatabaseMaintenanceService.PathsEqual(active, databasePath))
                return new ClientPause(null);

            var pause = new ClientPause(new ClientRepository(active));
            try
            {
                if (progress != null)
                    progress("Đang chờ các máy con rời dữ liệu...");
                WaitForEmpty(active);
                return pause;
            }
            catch
            {
                pause.Dispose();
                throw;
            }
        }

        private static void WaitForEmpty(string databasePath)
        {
            Stopwatch clock = Stopwatch.StartNew();
            while (AttachmentRepository.CountOtherPcs(databasePath) > 0)
            {
                if (clock.ElapsedMilliseconds > LeaveWaitMs + CutWaitMs)
                    throw new DataAccessException("Chưa ngắt được các máy con nên chưa làm gì. Hãy đóng phần mềm ở các máy con rồi thử lại.", null);
                if (clock.ElapsedMilliseconds > LeaveWaitMs)
                    AttachmentRepository.DisconnectOtherPcs(databasePath);
                Thread.Sleep(500);
            }
        }

        private void Renew()
        {
            try
            {
                _repo.SetSetting(SharedSettingNames.Paused, "1");
            }
            catch (DataAccessException ex)
            {
                UserError.WriteLog(ex);
            }
        }

        public void Dispose()
        {
            if (_repo == null)
                return;
            using (var stopped = new ManualResetEvent(false))
                if (_renew.Dispose(stopped))
                    stopped.WaitOne(); // lần làm mới đang chạy không được ghi lại cờ sau khi đã xóa
            try
            {
                _repo.DeleteSetting(SharedSettingNames.Paused);
            }
            catch (DataAccessException ex)
            {
                UserError.WriteLog(ex); // cờ tự hết hạn sau 60 giây
            }
        }
    }
}
