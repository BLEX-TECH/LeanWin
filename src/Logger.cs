using System;
using System.IO;

namespace LeanWin
{
    public static class Logger
    {
        private static readonly object Gate = new object();
        private static string _logPath;

        public static event Action<string> Line;

        public static string RootDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "LeanWin");
            }
        }

        public static string LogDir
        {
            get { return Path.Combine(RootDir, "logs"); }
        }

        public static string LogPath
        {
            get
            {
                if (_logPath == null)
                {
                    _logPath = Path.Combine(LogDir,
                        "leanwin-" + DateTime.Now.ToString("yyyyMMdd") + ".log");
                }
                return _logPath;
            }
        }

        public static void Info(string message)
        {
            Write("INFO", message);
        }

        public static void Warn(string message)
        {
            Write("WARN", message);
        }

        public static void Error(string message)
        {
            Write("ERROR", message);
        }

        private static void Write(string level, string message)
        {
            string line = DateTime.Now.ToString("HH:mm:ss") + " [" + level + "] " + message;
            lock (Gate)
            {
                try
                {
                    Directory.CreateDirectory(LogDir);
                    File.AppendAllText(LogPath, line + Environment.NewLine);
                }
                catch
                {
                    // Logging must never crash the app.
                }
            }

            Action<string> handler = Line;
            if (handler != null)
            {
                try
                {
                    handler(line);
                }
                catch
                {
                    // Subscribers are best-effort.
                }
            }
        }
    }
}
