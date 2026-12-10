using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;

namespace LeanWin
{
    public sealed class ShellResult
    {
        public int ExitCode { get; set; }
        public string StdOut { get; set; }
        public string StdErr { get; set; }
        public bool TimedOut { get; set; }

        public ShellResult()
        {
            StdOut = "";
            StdErr = "";
        }

        public bool Ok
        {
            get { return !TimedOut && ExitCode == 0; }
        }

        public string Combined
        {
            get
            {
                string s = (StdOut + " " + StdErr).Trim();
                return s;
            }
        }

        public string Tail(int maxChars)
        {
            string s = Combined;
            s = s.Replace("\r", " ").Replace("\n", " ").Trim();
            if (s.Length <= maxChars) return s;
            return s.Substring(s.Length - maxChars);
        }
    }

    public static class Shell
    {
        public static ShellResult Run(string fileName, string arguments, int timeoutMs)
        {
            ShellResult result = new ShellResult();
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(fileName, arguments);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.StandardErrorEncoding = Encoding.UTF8;
                psi.WindowStyle = ProcessWindowStyle.Hidden;

                using (Process p = new Process())
                {
                    p.StartInfo = psi;
                    p.Start();

                    Task<string> outTask = p.StandardOutput.ReadToEndAsync();
                    Task<string> errTask = p.StandardError.ReadToEndAsync();

                    if (!p.WaitForExit(timeoutMs))
                    {
                        result.TimedOut = true;
                        try { p.Kill(); } catch { }
                        try { p.WaitForExit(5000); } catch { }
                    }

                    result.StdOut = WaitText(outTask);
                    result.StdErr = WaitText(errTask);
                    result.ExitCode = result.TimedOut ? -1 : p.ExitCode;
                }
            }
            catch (Exception ex)
            {
                result.ExitCode = -2;
                result.StdErr = ex.Message;
            }
            return result;
        }

        public static ShellResult PowerShell(string script, int timeoutMs)
        {
            string preamble =
                "[Console]::OutputEncoding=[Text.Encoding]::UTF8;" +
                "$OutputEncoding=[Console]::OutputEncoding;" +
                "$ProgressPreference='SilentlyContinue';";
            string encoded = Convert.ToBase64String(
                Encoding.Unicode.GetBytes(preamble + script));
            string args = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded;
            return Run("powershell.exe", args, timeoutMs);
        }

        public static ShellResult Cmd(string arguments, int timeoutMs)
        {
            return Run("cmd.exe", "/d /c " + arguments, timeoutMs);
        }

        public static void OpenFolder(string path)
        {
            try
            {
                System.IO.Directory.CreateDirectory(path);
                Process.Start("explorer.exe", "\"" + path + "\"");
            }
            catch (Exception ex)
            {
                Logger.Warn("Could not open folder: " + ex.Message);
            }
        }

        private static string WaitText(Task<string> task)
        {
            try
            {
                if (task.Wait(5000)) return task.Result;
                return "";
            }
            catch
            {
                return "";
            }
        }
    }
}
