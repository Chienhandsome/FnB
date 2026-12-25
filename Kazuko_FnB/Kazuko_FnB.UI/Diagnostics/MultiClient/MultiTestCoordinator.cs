#if DEBUG
using System;
using System.Diagnostics;
using System.IO;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Diagnostics.MultiClient
{
    internal static class MultiTestCoordinator
    {
        public static readonly TimeSpan DefaultRoundTimeout = TimeSpan.FromSeconds(30);
        public static readonly TimeSpan DefaultOverallLimit = TimeSpan.FromMinutes(5);

        public static int RunCommand(string[] args)
        {
            MultiTestOptions options;
            string parseErr;
            if (!MultiTestOptions.TryParse(args, out options, out parseErr))
            {
                Console.Error.WriteLine(parseErr);
                string outErr;
                if (args != null && args.Length >= 4 && MultiTestSafety.ValidateOutputPath(args[3], out outErr))
                {
                    try
                    {
                        var failReport = new MultiTestReport
                        {
                            CaseName = args[2],
                            ToolError = parseErr
                        };
                        failReport.WriteToFile(Path.GetFullPath(args[3]));
                    }
                    catch
                    {
                    }
                }
                return 2;
            }

            AppCulture.ApplyToProcess();
            Msg.SilentForTest = true;

            var overallTimer = Stopwatch.StartNew();
            var report = new MultiTestReport
            {
                CaseName = options.TestCase.ToString(),
                Workers = options.Workers,
                Rounds = options.Rounds,
                DatabaseSizeBytes = new FileInfo(options.DatabasePath).Length
            };

            string workDir = Path.Combine(
                Path.GetDirectoryName(options.OutputFile) ?? Environment.CurrentDirectory,
                ".mt_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(workDir);

            string localPath = options.DatabasePath;
            try
            {
                options.DatabasePath = MultiTestSafety.JoinIfAsked(localPath);
                switch (options.TestCase)
                {
                    case MultiTestCase.C1:
                        CaseC1InvoiceNumber.Run(options, workDir, overallTimer, report);
                        break;
                    case MultiTestCase.C2:
                        CaseC2OpenTable.Run(options, workDir, overallTimer, report);
                        break;
                    case MultiTestCase.C3:
                        CaseC3PaymentDuplicate.Run(options, workDir, overallTimer, report);
                        break;
                    case MultiTestCase.C4:
                        CaseC4NegativeStock.Run(options, workDir, overallTimer, report);
                        break;
                    case MultiTestCase.C5:
                        CaseC5CardVoucherPoints.Run(options, workDir, overallTimer, report);
                        break;
                    case MultiTestCase.C6:
                        CaseC6Documents.Run(options, workDir, overallTimer, report);
                        break;
                    case MultiTestCase.C7:
                        CaseC7HoldTable.Run(options, workDir, overallTimer, report);
                        break;
                    case MultiTestCase.C8:
                        CaseC8KitchenSend.Run(options, workDir, overallTimer, report);
                        break;
                    case MultiTestCase.C9:
                        CaseC9MixedSales.Run(options, workDir, overallTimer, report);
                        break;
                }
            }
            catch (Exception ex)
            {
                report.ToolError = ex.GetType().Name + ": " + ex.Message;
                report.AddNote("Chi tiết lỗi công cụ: " + ex);
            }
            finally
            {
                overallTimer.Stop();
                report.TotalSeconds = overallTimer.Elapsed.TotalSeconds;
                try
                {
                    report.DatabaseSizeBytes = new FileInfo(localPath).Length;
                }
                catch
                {
                }

                try
                {
                    report.WriteToFile(options.OutputFile);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("Không ghi được tệp kết quả: " + ex.Message);
                }

                TryDeleteDirectory(workDir);
            }

            return report.ResolveExitCode();
        }

        public static PhaseExecutionSummary RunPhase(PhaseRunRequest req)
        {
            return MultiTestPhaseRunner.RunPhase(req);
        }

        private static void TryDeleteDirectory(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                return;
            try
            {
                Directory.Delete(dir, true);
            }
            catch
            {
            }
        }
    }
}
#endif
