using System;

namespace LeanWin
{
    public static class TaskStore
    {
        /// <summary>Returns true when enabled, false when disabled, null when the task is missing.</summary>
        public static bool? GetEnabled(string fullPath)
        {
            string dir;
            string name;
            SplitPath(fullPath, out dir, out name);
            if (name.Length == 0) return null;

            string script =
                "try { " +
                "  $t = Get-ScheduledTask -TaskPath '" + Escape(dir) + "' -TaskName '" + Escape(name) + "' -ErrorAction Stop; " +
                "  if ($t.State.ToString() -eq 'Disabled') { 'DISABLED' } else { 'ENABLED' } " +
                "} catch { 'MISSING' }";

            ShellResult r = Shell.PowerShell(script, 60000);
            string text = r.Combined.ToUpperInvariant();

            if (text.IndexOf("DISABLED", StringComparison.Ordinal) >= 0) return false;
            if (text.IndexOf("ENABLED", StringComparison.Ordinal) >= 0) return true;
            if (text.IndexOf("MISSING", StringComparison.Ordinal) >= 0) return null;

            Logger.Warn("Could not read scheduled task " + fullPath + ": " + r.Tail(200));
            return null;
        }

        public static bool SetEnabled(string fullPath, bool enabled)
        {
            string dir;
            string name;
            SplitPath(fullPath, out dir, out name);
            if (name.Length == 0) return false;

            string verb = enabled ? "Enable-ScheduledTask" : "Disable-ScheduledTask";
            string script =
                "try { " +
                "  " + verb + " -TaskPath '" + Escape(dir) + "' -TaskName '" + Escape(name) + "' -ErrorAction Stop | Out-Null; " +
                "  'OK' " +
                "} catch { 'ERROR: ' + $_.Exception.Message }";

            ShellResult r = Shell.PowerShell(script, 60000);
            if (r.Combined.IndexOf("OK", StringComparison.OrdinalIgnoreCase) >= 0) return true;

            Logger.Warn("Could not change scheduled task " + fullPath + ": " + r.Tail(250));
            return false;
        }

        public static void SplitPath(string fullPath, out string dir, out string name)
        {
            dir = "\\";
            name = "";
            if (string.IsNullOrEmpty(fullPath)) return;

            string p = fullPath.Trim();
            int last = p.LastIndexOf('\\');
            if (last < 0)
            {
                name = p;
                return;
            }

            name = p.Substring(last + 1);
            dir = p.Substring(0, last + 1);
            if (dir.Length == 0) dir = "\\";
        }

        private static string Escape(string text)
        {
            if (text == null) return "";
            return text.Replace("'", "''");
        }
    }
}
