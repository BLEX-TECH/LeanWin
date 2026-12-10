using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace LeanWin
{
    public sealed class AppxMatch
    {
        public string Name { get; set; }
        public string FullName { get; set; }

        public AppxMatch()
        {
            Name = "";
            FullName = "";
        }
    }

    public static class AppxStore
    {
        /// <summary>Lists installed Store packages: package name -> full package names.</summary>
        public static Dictionary<string, List<string>> ListInstalled()
        {
            Dictionary<string, List<string>> map =
                new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

            ShellResult r = Shell.PowerShell(
                "Get-AppxPackage | ForEach-Object { $_.Name + '|' + $_.PackageFullName }",
                180000);

            if (!r.Ok)
            {
                Logger.Warn("Could not list Store apps: " + r.Tail(300));
                return map;
            }

            string[] lines = r.StdOut.Split(
                new string[] { "\r\n", "\n" },
                StringSplitOptions.RemoveEmptyEntries);

            foreach (string raw in lines)
            {
                string line = raw.Trim();
                int idx = line.IndexOf('|');
                if (idx <= 0) continue;
                string name = line.Substring(0, idx).Trim();
                string full = line.Substring(idx + 1).Trim();
                if (name.Length == 0 || full.Length == 0) continue;
                if (!map.ContainsKey(name)) map[name] = new List<string>();
                map[name].Add(full);
            }
            return map;
        }

        public static List<AppxMatch> Match(Dictionary<string, List<string>> map, string pattern)
        {
            List<AppxMatch> matches = new List<AppxMatch>();
            if (map == null || string.IsNullOrEmpty(pattern)) return matches;

            Regex regex = new Regex(
                "^" + Regex.Escape(pattern).Replace("\\*", ".*") + "$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

            foreach (KeyValuePair<string, List<string>> pair in map)
            {
                if (!regex.IsMatch(pair.Key)) continue;
                foreach (string full in pair.Value)
                {
                    AppxMatch m = new AppxMatch();
                    m.Name = pair.Key;
                    m.FullName = full;
                    matches.Add(m);
                }
            }
            return matches;
        }

        /// <summary>Removes matching packages for the current user and verifies they are gone.</summary>
        public static bool RemoveAndVerify(string pattern, out string message)
        {
            string p = Escape(pattern);
            string script =
                "$p = '" + p + "'; " +
                "$before = @(Get-AppxPackage -Name $p -ErrorAction SilentlyContinue); " +
                "if ($before.Count -eq 0) { 'NONE'; exit 0 }; " +
                "$before | Remove-AppxPackage -ErrorAction SilentlyContinue; " +
                "Start-Sleep -Milliseconds 400; " +
                "$after = @(Get-AppxPackage -Name $p -ErrorAction SilentlyContinue); " +
                "if ($after.Count -eq 0) { 'REMOVED' } else { 'REMAINING:' + $after.Count }";

            ShellResult r = Shell.PowerShell(script, 180000);
            message = r.Combined;

            if (message.IndexOf("NONE", StringComparison.Ordinal) >= 0)
            {
                message = "not installed";
                return false;
            }
            if (message.IndexOf("REMOVED", StringComparison.Ordinal) >= 0) return true;

            if (message.IndexOf("REMAINING", StringComparison.Ordinal) >= 0)
            {
                message = "still installed after removal (protected Store app?)";
                return false;
            }

            message = "removal failed: " + r.Tail(200);
            return false;
        }

        /// <summary>Best-effort re-registration of a previously removed Store app.</summary>
        public static bool ReRegister(string packageName, out string message)
        {
            string p = Escape(packageName);
            string script =
                "$n = '" + p + "'; " +
                "$pkg = @(Get-AppxPackage -AllUsers -Name $n -ErrorAction SilentlyContinue) | Select-Object -First 1; " +
                "if (-not $pkg) { 'MISSING'; exit 0 }; " +
                "try { " +
                "  Add-AppxPackage -DisableDevelopmentMode -Register (Join-Path $pkg.InstallLocation 'AppxManifest.xml') -ErrorAction Stop; " +
                "  'RESTORED' " +
                "} catch { 'ERROR: ' + $_.Exception.Message }";

            ShellResult r = Shell.PowerShell(script, 180000);
            message = r.Combined;

            if (message.IndexOf("RESTORED", StringComparison.Ordinal) >= 0) return true;
            if (message.IndexOf("MISSING", StringComparison.Ordinal) >= 0)
            {
                message = "package no longer on disk - reinstall it from the Microsoft Store";
                return false;
            }
            message = "re-register failed: " + r.Tail(200);
            return false;
        }

        private static string Escape(string text)
        {
            if (text == null) return "";
            return text.Replace("'", "''");
        }
    }
}
