using System;
using Microsoft.Win32;

namespace LeanWin
{
    public static class ServiceStore
    {
        private const string ServicesPath = "SYSTEM\\CurrentControlSet\\Services\\";

        public static bool Exists(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            using (RegistryKey baseKey = RegistryStore.OpenBase(RegistryHive.LocalMachine))
            {
                using (RegistryKey key = baseKey.OpenSubKey(ServicesPath + name, false))
                {
                    return key != null;
                }
            }
        }

        /// <summary>Returns Automatic, AutomaticDelayed, Manual, Disabled, Boot, System or Unknown.</summary>
        public static string GetStartMode(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Unknown";
            try
            {
                using (RegistryKey baseKey = RegistryStore.OpenBase(RegistryHive.LocalMachine))
                {
                    using (RegistryKey key = baseKey.OpenSubKey(ServicesPath + name, false))
                    {
                        if (key == null) return "Unknown";
                        object startObj = key.GetValue("Start");
                        object delayedObj = key.GetValue("DelayedAutostart");
                        int start = startObj == null ? -1 : Convert.ToInt32(startObj);
                        bool delayed = delayedObj != null && Convert.ToInt32(delayedObj) == 1;

                        switch (start)
                        {
                            case 0: return "Boot";
                            case 1: return "System";
                            case 2: return delayed ? "AutomaticDelayed" : "Automatic";
                            case 3: return "Manual";
                            case 4: return "Disabled";
                            default: return "Unknown";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("Could not read service start mode for " + name + ": " + ex.Message);
                return "Unknown";
            }
        }

        /// <summary>Returns Stopped, Running, StartPending, StopPending, Paused or Unknown.</summary>
        public static string GetStatus(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Unknown";
            ShellResult r = Shell.Run("sc.exe", "query \"" + name + "\"", 15000);
            if (!r.Ok) return "Unknown";
            string text = r.StdOut;

            // Fast path for English output.
            int idx = text.IndexOf("STATE", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                int colon = text.IndexOf(':', idx);
                if (colon >= 0)
                {
                    string state = ParseStateLine(text.Substring(colon + 1).Trim());
                    if (state != null) return state;
                }
            }

            // sc.exe is localized, so also look for the only line whose value is a small
            // integer (1-7) followed by a state word. Type/exit-code lines do not match.
            foreach (string raw in text.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None))
            {
                int colon = raw.IndexOf(':');
                if (colon < 0) continue;
                string state = ParseStateLine(raw.Substring(colon + 1).Trim());
                if (state != null) return state;
            }

            return "Unknown";
        }

        private static string ParseStateLine(string rest)
        {
            if (string.IsNullOrEmpty(rest)) return null;
            int space = rest.IndexOf(' ');
            string token = space > 0 ? rest.Substring(0, space) : rest;
            int state;
            if (!int.TryParse(token, out state)) return null;

            switch (state)
            {
                case 1: return "Stopped";
                case 2: return "StartPending";
                case 3: return "StopPending";
                case 4: return "Running";
                case 5: return "ContinuePending";
                case 6: return "PausePending";
                case 7: return "Paused";
                default: return null;
            }
        }

        public static bool SetStartMode(string name, string mode)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string scMode;
            bool delayed = false;

            switch (mode)
            {
                case "Automatic": scMode = "auto"; break;
                case "AutomaticDelayed": scMode = "auto"; delayed = true; break;
                case "Manual": scMode = "demand"; break;
                case "Disabled": scMode = "disabled"; break;
                case "Boot": scMode = "boot"; break;
                case "System": scMode = "system"; break;
                default: scMode = "demand"; break;
            }

            try
            {
                using (RegistryKey baseKey = RegistryStore.OpenBase(RegistryHive.LocalMachine))
                {
                    using (RegistryKey key = baseKey.OpenSubKey(ServicesPath + name, true))
                    {
                        if (key == null)
                        {
                            return false;
                        }
                        key.SetValue("DelayedAutostart", delayed ? 1 : 0, RegistryValueKind.DWord);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("Could not set delayed start for " + name + ": " + ex.Message);
            }

            ShellResult r = Shell.Run("sc.exe", "config \"" + name + "\" start= " + scMode, 20000);
            if (!r.Ok)
            {
                Logger.Warn("sc config failed for " + name + ": " + r.Tail(200));
            }
            return r.Ok;
        }

        public static bool Stop(string name)
        {
            ShellResult r = Shell.Run("sc.exe", "stop \"" + name + "\"", 30000);
            if (r.Ok) return true;

            string text = r.Combined.ToUpperInvariant();
            // 1062 = service not started, 1060 = service does not exist.
            if (text.IndexOf("1062", StringComparison.Ordinal) >= 0) return true;
            if (text.IndexOf("STOP_PENDING", StringComparison.Ordinal) >= 0) return true;
            Logger.Warn("Could not stop service " + name + ": " + r.Tail(200));
            return false;
        }

        public static bool Start(string name)
        {
            ShellResult r = Shell.Run("sc.exe", "start \"" + name + "\"", 30000);
            if (r.Ok) return true;
            string text = r.Combined.ToUpperInvariant();
            if (text.IndexOf("1056", StringComparison.Ordinal) >= 0) return true; // already running
            if (text.IndexOf("START_PENDING", StringComparison.Ordinal) >= 0) return true;
            Logger.Warn("Could not start service " + name + ": " + r.Tail(200));
            return false;
        }
    }
}
