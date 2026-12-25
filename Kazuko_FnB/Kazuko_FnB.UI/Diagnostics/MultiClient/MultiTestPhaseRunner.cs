#if DEBUG
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Newtonsoft.Json;

namespace Kazuko_FnB.UI.Diagnostics.MultiClient
{
    internal sealed class PhaseRunRequest
    {
        public string PhaseName { get; set; }
        public string DatabasePath { get; set; }
        public string WorkDirectory { get; set; }
        public string StoreId { get; set; }
        public string StoreName { get; set; }
        public string WarehouseId { get; set; }
        public int RoundCount { get; set; }
        public List<List<WorkerRoundTask>> TasksByWorker { get; set; }
        public Stopwatch OverallTimer { get; set; }
        public TimeSpan OverallLimit { get; set; }
        public TimeSpan RoundTimeout { get; set; }
    }

    internal sealed class PhaseExecutionSummary
    {
        public readonly List<WorkerRoundResult> Results = new List<WorkerRoundResult>();
        public readonly List<string> Notes = new List<string>();
        public int HangCount { get; set; }
        public int UnexpectedWorkerExits { get; set; }
        public bool TimedOutOverall { get; set; }
    }

    internal static class MultiTestPhaseRunner
    {
        /// <summary>Tệp CSDL thử truyền cho tiến trình con; tiến trình con tự nối như máy con nếu được đặt.</summary>
        private static string LocalPath
        {
            get { return Path.GetFullPath(Environment.GetCommandLineArgs()[2]); }
        }

        private sealed class WorkerSlot : IDisposable
        {
            public int WorkerIndex;
            public string SlotTag;
            public Process Process;
            public EventWaitHandle ReadyEvent;
            public EventWaitHandle GoEvent;
            public EventWaitHandle DoneEvent;

            public void KillAndDispose()
            {
                if (Process != null)
                {
                    try
                    {
                        if (!Process.HasExited)
                        {
                            Process.Kill();
                            Process.WaitForExit(3000);
                        }
                    }
                    catch
                    {
                    }
                    try { Process.Dispose(); } catch { }
                    Process = null;
                }
                if (ReadyEvent != null) { try { ReadyEvent.Dispose(); } catch { } ReadyEvent = null; }
                if (GoEvent != null) { try { GoEvent.Dispose(); } catch { } GoEvent = null; }
                if (DoneEvent != null) { try { DoneEvent.Dispose(); } catch { } DoneEvent = null; }
            }

            public void Dispose()
            {
                KillAndDispose();
            }
        }

        public static PhaseExecutionSummary RunPhase(PhaseRunRequest req)
        {
            var summary = new PhaseExecutionSummary();
            if (req == null || req.TasksByWorker == null || req.TasksByWorker.Count == 0 || req.RoundCount <= 0)
                return summary;

            string runId = Guid.NewGuid().ToString("N");
            string exePath = ResolveCurrentExePath();
            int workerCount = req.TasksByWorker.Count;
            var slots = new WorkerSlot[workerCount];
            var generations = new int[workerCount];
            var allResultFiles = new List<string>();
            EventWaitHandle stopEvent = null;
            FbConnection keepOpen = null;
            FbConnection keepStationsOpen = null;

            try
            {
                // Bản nhúng xóa tệp khóa chung (fb_lock_*) khi kết nối cuối cùng đóng. Các tiến trình cùng đóng rồi cùng mở
                // thì lần mở sau hỏng (isc 335544373), không liên quan nghiệp vụ. Giữ một kết nối, như máy chủ thật luôn làm.
                keepOpen = KazukoConnection.Open(req.DatabasePath);
                if (KitchenStationStore.Exists(req.DatabasePath))
                    keepStationsOpen = KazukoConnection.Open(KitchenStationStore.PathFor(req.DatabasePath));

                stopEvent = new EventWaitHandle(false, EventResetMode.ManualReset, "Local\\KazukoMT_" + runId + "_STOP");

                for (int w = 0; w < workerCount; w++)
                    slots[w] = SpawnWorker(exePath, req, runId, w, ++generations[w], 0, allResultFiles);

                if (!WaitAllReady(slots, slots, req.RoundTimeout, req.OverallTimer, req.OverallLimit, summary))
                {
                    summary.TimedOutOverall = true;
                    return summary;
                }

                for (int r = 0; r < req.RoundCount; r++)
                {
                    if (req.OverallTimer.Elapsed >= req.OverallLimit)
                    {
                        summary.TimedOutOverall = true;
                        summary.Notes.Add("Hết giới hạn 5 phút tại vòng " + (r + 1) + " (" + req.PhaseName + ").");
                        break;
                    }

                    if (!EnsureAllAlive(exePath, req, runId, slots, generations, r, allResultFiles, summary))
                    {
                        summary.TimedOutOverall = true;
                        break;
                    }

                    var pending = new List<WorkerSlot>(workerCount);
                    for (int w = 0; w < workerCount; w++)
                    {
                        if (slots[w] != null && r < req.TasksByWorker[w].Count)
                            pending.Add(slots[w]);
                    }

                    for (int i = 0; i < pending.Count; i++)
                        pending[i].GoEvent.Set();

                    WaitRoundCompletion(req, r, pending, slots, summary);
                    if (summary.TimedOutOverall)
                        break;
                }

                stopEvent.Set();
                WaitCleanExit(slots, TimeSpan.FromSeconds(5));
            }
            finally
            {
                if (stopEvent != null)
                {
                    try { stopEvent.Set(); } catch { }
                }
                for (int w = 0; w < slots.Length; w++)
                {
                    if (slots[w] != null)
                    {
                        slots[w].KillAndDispose();
                        slots[w] = null;
                    }
                }
                if (stopEvent != null)
                {
                    try { stopEvent.Dispose(); } catch { }
                }
                if (keepOpen != null)
                    keepOpen.Dispose();
                if (keepStationsOpen != null)
                    keepStationsOpen.Dispose();
            }

            ReadAllWorkerResults(allResultFiles, summary);
            return summary;
        }

        private static WorkerSlot SpawnWorker(
            string exePath,
            PhaseRunRequest req,
            string runId,
            int workerIndex,
            int generation,
            int startRound,
            List<string> allResultFiles)
        {
            string slotTag = "w" + workerIndex + "_g" + generation;
            string prefix = "Local\\KazukoMT_" + runId + "_";

            var slot = new WorkerSlot
            {
                WorkerIndex = workerIndex,
                SlotTag = slotTag,
                ReadyEvent = new EventWaitHandle(false, EventResetMode.AutoReset, prefix + slotTag + "_READY"),
                GoEvent = new EventWaitHandle(false, EventResetMode.AutoReset, prefix + slotTag + "_GO"),
                DoneEvent = new EventWaitHandle(false, EventResetMode.AutoReset, prefix + slotTag + "_DONE")
            };

            string jobFile = Path.Combine(req.WorkDirectory, "job_" + runId + "_" + slotTag + ".json");
            string resultFile = Path.Combine(req.WorkDirectory, "res_" + runId + "_" + slotTag + ".jsonl");
            allResultFiles.Add(resultFile);

            var job = new WorkerJobSpec
            {
                RunId = runId,
                SlotTag = slotTag,
                WorkerIndex = workerIndex,
                CoordinatorPid = Process.GetCurrentProcess().Id,
                UserId = "mt-user-" + (workerIndex + 1).ToString("00", CultureInfo.InvariantCulture),
                UserName = "multitest",
                StoreId = req.StoreId,
                StoreName = req.StoreName,
                WarehouseId = req.WarehouseId,
                StartRound = startRound,
                Rounds = req.TasksByWorker[workerIndex]
            };
            File.WriteAllText(jobFile, JsonConvert.SerializeObject(job), new UTF8Encoding(false));

            string arguments = "--multi-test-worker "
                + MultiTestSafety.QuoteArg(LocalPath) + " "
                + MultiTestSafety.QuoteArg(jobFile) + " "
                + MultiTestSafety.QuoteArg(resultFile);

            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetDirectoryName(exePath) ?? Environment.CurrentDirectory
            };

            try
            {
                slot.Process = Process.Start(psi);
                if (slot.Process == null)
                    throw new InvalidOperationException("Process.Start trả null cho tiến trình con " + slotTag);
            }
            catch
            {
                slot.KillAndDispose();
                throw;
            }

            return slot;
        }

        private static bool WaitAllReady(
            WorkerSlot[] allSlots,
            IList<WorkerSlot> toWait,
            TimeSpan timeout,
            Stopwatch overallTimer,
            TimeSpan overallLimit,
            PhaseExecutionSummary summary)
        {
            var pending = new List<WorkerSlot>();
            for (int i = 0; i < toWait.Count; i++)
                if (toWait[i] != null)
                    pending.Add(toWait[i]);

            Stopwatch sw = Stopwatch.StartNew();
            while (pending.Count > 0)
            {
                if (overallTimer.Elapsed >= overallLimit)
                {
                    summary.Notes.Add("Hết giới hạn 5 phút khi chờ tiến trình con khởi động.");
                    return false;
                }
                if (sw.Elapsed >= timeout)
                {
                    summary.HangCount++;
                    summary.Notes.Add("Quá hạn chờ " + pending.Count + " tiến trình con báo sẵn sàng.");
                    return false;
                }

                var handles = new WaitHandle[pending.Count];
                for (int i = 0; i < pending.Count; i++)
                    handles[i] = pending[i].ReadyEvent;

                int idx = WaitHandle.WaitAny(handles, 200);
                if (idx >= 0 && idx < pending.Count)
                {
                    pending.RemoveAt(idx);
                    continue;
                }

                for (int i = pending.Count - 1; i >= 0; i--)
                {
                    WorkerSlot s = pending[i];
                    if (HasProcessExited(s.Process))
                    {
                        int exitCode = TryGetExitCode(s.Process);
                        summary.UnexpectedWorkerExits++;
                        summary.Notes.Add("Tiến trình con " + s.SlotTag + " thoát khi khởi động (mã " + exitCode + ").");
                        s.KillAndDispose();
                        if (s.WorkerIndex >= 0 && s.WorkerIndex < allSlots.Length && ReferenceEquals(allSlots[s.WorkerIndex], s))
                            allSlots[s.WorkerIndex] = null;
                        pending.RemoveAt(i);
                        return false;
                    }
                }
            }
            return true;
        }

        private static bool EnsureAllAlive(
            string exePath,
            PhaseRunRequest req,
            string runId,
            WorkerSlot[] slots,
            int[] generations,
            int currentRound,
            List<string> allResultFiles,
            PhaseExecutionSummary summary)
        {
            var spawned = new List<WorkerSlot>();
            for (int w = 0; w < slots.Length; w++)
            {
                if (slots[w] != null && !HasProcessExited(slots[w].Process))
                    continue;

                if (slots[w] != null)
                {
                    int exitCode = TryGetExitCode(slots[w].Process);
                    summary.UnexpectedWorkerExits++;
                    summary.Notes.Add("Tiến trình con " + slots[w].SlotTag + " thoát trước vòng " + (currentRound + 1) + " (mã " + exitCode + "), tạo tiến trình thay thế.");
                    slots[w].KillAndDispose();
                    slots[w] = null;
                }

                WorkerSlot replacement = SpawnWorker(exePath, req, runId, w, ++generations[w], currentRound, allResultFiles);
                slots[w] = replacement;
                spawned.Add(replacement);
            }

            if (spawned.Count == 0)
                return true;

            return WaitAllReady(slots, spawned, req.RoundTimeout, req.OverallTimer, req.OverallLimit, summary);
        }

        private static void WaitRoundCompletion(
            PhaseRunRequest req,
            int roundIndex,
            List<WorkerSlot> pending,
            WorkerSlot[] slots,
            PhaseExecutionSummary summary)
        {
            Stopwatch roundSw = Stopwatch.StartNew();
            while (pending.Count > 0)
            {
                if (req.OverallTimer.Elapsed >= req.OverallLimit)
                {
                    summary.TimedOutOverall = true;
                    summary.Notes.Add("Hết giới hạn 5 phút trong vòng " + (roundIndex + 1) + " (" + req.PhaseName + ").");
                    return;
                }

                if (roundSw.Elapsed >= req.RoundTimeout)
                {
                    summary.HangCount++;
                    var hungNames = new List<string>(pending.Count);
                    for (int i = 0; i < pending.Count; i++)
                    {
                        WorkerSlot s = pending[i];
                        hungNames.Add(s.SlotTag);
                        s.KillAndDispose();
                        slots[s.WorkerIndex] = null;
                    }
                    summary.Notes.Add("Treo (>30s) ở " + req.PhaseName + " vòng " + (roundIndex + 1) + ": tắt " + string.Join(", ", hungNames.ToArray()) + ".");
                    return;
                }

                var handles = new WaitHandle[pending.Count];
                for (int i = 0; i < pending.Count; i++)
                    handles[i] = pending[i].DoneEvent;

                int remainingMs = (int)Math.Max(10, Math.Min(250, (req.RoundTimeout - roundSw.Elapsed).TotalMilliseconds));
                int idx = WaitHandle.WaitAny(handles, remainingMs);
                if (idx >= 0 && idx < pending.Count)
                {
                    pending.RemoveAt(idx);
                    continue;
                }

                for (int i = pending.Count - 1; i >= 0; i--)
                {
                    WorkerSlot s = pending[i];
                    if (HasProcessExited(s.Process))
                    {
                        // Xong vòng cuối rồi thoát ngay sau lần chờ ở trên: đã báo xong thì không phải bất thường.
                        if (s.DoneEvent.WaitOne(0))
                        {
                            pending.RemoveAt(i);
                            continue;
                        }
                        int exitCode = TryGetExitCode(s.Process);
                        summary.UnexpectedWorkerExits++;
                        summary.Notes.Add("Tiến trình con " + s.SlotTag + " thoát bất thường trong " + req.PhaseName + " vòng " + (roundIndex + 1) + " (mã " + exitCode + ").");
                        s.KillAndDispose();
                        slots[s.WorkerIndex] = null;
                        pending.RemoveAt(i);
                    }
                }
            }
        }

        private static void WaitCleanExit(WorkerSlot[] slots, TimeSpan timeout)
        {
            Stopwatch sw = Stopwatch.StartNew();
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null || slots[i].Process == null)
                    continue;
                int remainingMs = (int)Math.Max(0, (timeout - sw.Elapsed).TotalMilliseconds);
                if (remainingMs <= 0)
                    return;
                try
                {
                    if (!slots[i].Process.HasExited)
                        slots[i].Process.WaitForExit(remainingMs);
                }
                catch
                {
                }
            }
        }

        private static void ReadAllWorkerResults(List<string> resultFiles, PhaseExecutionSummary summary)
        {
            for (int i = 0; i < resultFiles.Count; i++)
            {
                string path = resultFiles[i];
                if (!File.Exists(path))
                    continue;
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int j = 0; j < lines.Length; j++)
                {
                    string line = lines[j];
                    if (string.IsNullOrWhiteSpace(line))
                        continue;
                    try
                    {
                        WorkerRoundResult r = JsonConvert.DeserializeObject<WorkerRoundResult>(line);
                        if (r != null)
                            summary.Results.Add(r);
                    }
                    catch
                    {
                        summary.Notes.Add("Không đọc được dòng kết quả con ở " + Path.GetFileName(path) + " dòng " + (j + 1) + ".");
                    }
                }
            }
        }

        private static string ResolveCurrentExePath()
        {
            try
            {
                string mod = Process.GetCurrentProcess().MainModule.FileName;
                if (!string.IsNullOrEmpty(mod) && File.Exists(mod))
                    return mod;
            }
            catch
            {
            }
            return Assembly.GetExecutingAssembly().Location;
        }

        private static bool HasProcessExited(Process proc)
        {
            if (proc == null)
                return true;
            try { return proc.HasExited; }
            catch { return true; }
        }

        private static int TryGetExitCode(Process proc)
        {
            if (proc == null)
                return -1;
            try { return proc.ExitCode; }
            catch { return -1; }
        }
    }
}
#endif
