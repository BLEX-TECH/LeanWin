using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace LeanWin
{
    public static class Cli
    {
        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int processId);

        [DllImport("kernel32.dll")]
        private static extern bool AllocConsole();

        public static int Run(string[] args)
        {
            bool redirected = false;
            try { redirected = Console.IsOutputRedirected; }
            catch { }

            bool attached = false;
            if (!redirected)
            {
                attached = AttachConsole(-1);
                if (!attached) AllocConsole();
            }

            try { Console.OutputEncoding = Encoding.UTF8; } catch { }

            try
            {
                return Execute(args);
            }
            catch (Exception ex)
            {
                Console.WriteLine("ERROR: " + ex.Message);
                return 2;
            }
            finally
            {
                if (!redirected && !attached)
                {
                    Console.WriteLine();
                    Console.WriteLine("Press Enter to close...");
                    try { Console.ReadLine(); } catch { }
                }
            }
        }

        private static int Execute(string[] args)
        {
            string command = args[0].ToLowerInvariant();
            bool yes = Has(args, "--yes");
            bool dry = Has(args, "--dry-run");

            bool changesSystem =
                command == "--apply-recommended" ||
                command == "--apply-aggressive" ||
                command == "--apply-max" ||
                command == "--revert-latest";

            if (changesSystem && !dry && !SystemInfo.IsAdmin)
            {
                Console.WriteLine("This command needs administrator rights.");
                Console.WriteLine("Right-click LeanWin.exe and choose 'Run as administrator'.");
                return 4;
            }

            switch (command)
            {
                case "--help":
                case "-h":
                case "/?":
                    PrintHelp();
                    return 0;

                case "--audit":
                    return Audit();

                case "--apply-recommended":
                    return Apply("recommended", yes, dry);

                case "--apply-aggressive":
                    return Apply("aggressive", yes, dry);

                case "--apply-max":
                    return Apply("max", yes, dry);

                case "--revert-latest":
                    return RevertLatest(yes);

                default:
                    PrintHelp();
                    return 2;
            }
        }

        private static void PrintHelp()
        {
            Console.WriteLine("LeanWin " + typeof(Cli).Assembly.GetName().Version);
            Console.WriteLine("Safe, reversible Windows 10/11 debloater.");
            Console.WriteLine();
            Console.WriteLine("Usage:");
            Console.WriteLine("  LeanWin.exe                        Launch the graphical app");
            Console.WriteLine("  LeanWin.exe --audit                Print system state (changes nothing)");
            Console.WriteLine("  LeanWin.exe --apply-recommended    Apply the safe preset");
            Console.WriteLine("  LeanWin.exe --apply-aggressive     Apply safe + moderate changes");
            Console.WriteLine("  LeanWin.exe --apply-max            Apply everything (including advanced)");
            Console.WriteLine("  LeanWin.exe --revert-latest        Undo the newest backup");
            Console.WriteLine();
            Console.WriteLine("Options:");
            Console.WriteLine("  --dry-run    List what a preset would do, change nothing");
            Console.WriteLine("  --yes        Skip the interactive YES confirmation");
            Console.WriteLine();
            Console.WriteLine("Backups: %ProgramData%\\LeanWin\\backups");
        }

        private static int Audit()
        {
            SystemSnapshot snap = SystemInfo.Capture();
            List<string> issues = Catalog.Validate();

            int safe = 0;
            int moderate = 0;
            int advanced = 0;
            foreach (Tweak t in Catalog.All)
            {
                if (t.Risk == RiskLevel.Safe) safe++;
                else if (t.Risk == RiskLevel.Moderate) moderate++;
                else advanced++;
            }

            Console.WriteLine("LeanWin audit (nothing is changed)");
            Console.WriteLine("  Windows:   " + snap.WindowsName + " build " + snap.WindowsBuild);
            Console.WriteLine("  Processes: " + snap.Processes);
            Console.WriteLine("  Memory:    " + snap.RamUsedGb.ToString("0.0") + " GB used of " +
                snap.RamTotalGb.ToString("0.0") + " GB");
            Console.WriteLine("  Admin:     " + SystemInfo.IsAdmin);
            Console.WriteLine();
            Console.WriteLine("  Tweaks:    " + Catalog.All.Count + " total (" +
                safe + " safe, " + moderate + " moderate, " + advanced + " advanced)");
            Console.WriteLine("  Presets:   recommended=" + Catalog.SelectPreset("recommended").Count +
                ", aggressive=" + Catalog.SelectPreset("aggressive").Count +
                ", max=" + Catalog.SelectPreset("max").Count);
            Console.WriteLine("  Backups:   " + BackupStore.List().Count + " in " + BackupStore.BackupDir);
            Console.WriteLine();

            if (issues.Count == 0)
            {
                Console.WriteLine("  Catalog validation: OK");
            }
            else
            {
                Console.WriteLine("  Catalog validation: " + issues.Count + " issue(s)");
                foreach (string issue in issues) Console.WriteLine("    - " + issue);
            }

            Console.WriteLine();
            Console.WriteLine("Top memory processes:");
            foreach (MemProcess p in snap.TopProcesses)
            {
                Console.WriteLine("  " + p.RamMb.ToString("0").PadLeft(6) + " MB  " + p.Name);
            }

            return 0;
        }

        private static int Apply(string preset, bool yes, bool dry)
        {
            List<Tweak> tweaks = Catalog.SelectPreset(preset);
            Console.WriteLine("Preset '" + preset + "': " + tweaks.Count + " changes");
            Console.WriteLine();

            foreach (Tweak t in tweaks)
            {
                Console.WriteLine("  [" + t.RiskLabel.PadRight(8) + "] " + t.Name);
            }

            Console.WriteLine();
            if (dry)
            {
                Console.WriteLine("Dry run - nothing was changed.");
                return 0;
            }

            if (!yes)
            {
                Console.Write("Type YES to apply these changes: ");
                string answer = Console.ReadLine();
                if (answer == null || answer.Trim() != "YES")
                {
                    Console.WriteLine("Cancelled.");
                    return 1;
                }
            }

            TweakRunner runner = new TweakRunner();
            RunSummary summary = runner.Apply(tweaks, true, null, "CLI --apply-" + preset);

            Console.WriteLine();
            Console.WriteLine("Applied: " + summary.Success + ", failed: " + summary.Failed +
                ", skipped: " + summary.Skipped);
            Console.WriteLine("Restore point: " + summary.RestorePointMessage);
            Console.WriteLine("Backup: " + (summary.Backup != null && !string.IsNullOrEmpty(summary.Backup.Id)
                ? System.IO.Path.Combine(BackupStore.BackupDir, "backup-" + summary.Backup.Id + ".json")
                : "(none)"));

            if (summary.Errors.Count > 0)
            {
                Console.WriteLine();
                Console.WriteLine("Errors:");
                foreach (string error in summary.Errors) Console.WriteLine("  - " + error);
            }

            return summary.Failed > 0 ? 3 : 0;
        }

        private static int RevertLatest(bool yes)
        {
            BackupFile backup = BackupStore.Latest();
            if (backup == null)
            {
                Console.WriteLine("No backups found in " + BackupStore.BackupDir);
                return 1;
            }

            if (backup.AppliedCount == 0)
            {
                Console.WriteLine("The newest backup (" + backup.Id + ") has no applied changes left to restore.");
                return 0;
            }

            Console.WriteLine("Newest backup: " + backup.CreatedLocal + " (" + backup.Entries.Count + " entries)");
            Console.WriteLine("Windows: " + backup.Windows);

            if (!yes)
            {
                Console.Write("Type YES to restore this session: ");
                string answer = Console.ReadLine();
                if (answer == null || answer.Trim() != "YES")
                {
                    Console.WriteLine("Cancelled.");
                    return 1;
                }
            }

            TweakRunner runner = new TweakRunner();
            RunSummary summary = runner.Revert(backup, null);

            Console.WriteLine("Restored: " + summary.Success + ", failed: " + summary.Failed);
            foreach (string error in summary.Errors) Console.WriteLine("  - " + error);
            return summary.Failed > 0 ? 3 : 0;
        }

        private static bool Has(string[] args, string flag)
        {
            foreach (string a in args)
            {
                if (string.Equals(a, flag, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
