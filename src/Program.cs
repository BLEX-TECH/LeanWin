using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace LeanWin
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            if (args != null && args.Length > 0)
            {
                Environment.ExitCode = Cli.Run(args);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (!SystemInfo.IsAdmin)
            {
                MessageBox.Show(
                    "LeanWin needs administrator rights to change services and HKLM registry keys.\r\n\r\n" +
                    "Close this window and run LeanWin.exe as administrator.",
                    "LeanWin",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                Logger.Error("Unhandled UI error: " + e.Exception);
                MessageBox.Show(
                    "Unexpected error:\r\n" + e.Exception.Message +
                    "\r\n\r\nDetails were written to:\r\n" + Logger.LogPath,
                    "LeanWin",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            };

            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                Logger.Error("Unhandled error: " + e.ExceptionObject);
            };

            foreach (string issue in Catalog.Validate())
            {
                Logger.Warn("Catalog: " + issue);
            }

            Logger.Info("LeanWin started. " + SystemInfo.WindowsShort);
            Application.Run(new MainForm());
        }
    }
}
