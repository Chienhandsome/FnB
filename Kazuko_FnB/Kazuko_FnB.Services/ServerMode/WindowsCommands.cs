using System;
using System.Diagnostics;
using System.IO;

namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>Chạy lệnh có sẵn của Windows (sc, netsh) theo đường dẫn đầy đủ, không qua cmd.</summary>
    internal static class WindowsCommands
    {
        private const int TimeoutMs = 30000;

        public static int Run(string exe, string arguments)
        {
            var psi = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), exe),
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (Process p = Process.Start(psi))
            {
                if (!p.WaitForExit(TimeoutMs))
                {
                    p.Kill();
                    throw new TimeoutException(exe + " " + arguments);
                }
                return p.ExitCode;
            }
        }

        public static void Require(string exe, string arguments)
        {
            int code = Run(exe, arguments);
            if (code != 0)
                throw new InvalidOperationException(exe + " " + arguments + " -> " + code);
        }
    }
}
