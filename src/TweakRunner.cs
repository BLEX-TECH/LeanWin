using System;
using System.Collections.Generic;

namespace LeanWin
{
    public sealed class RunSummary
    {
        public int Success { get; set; }
        public int Failed { get; set; }
        public int Skipped { get; set; }
        public bool RestorePoint { get; set; }
        public string RestorePointMessage { get; set; }
        public List<string> Errors { get; set; }
        public BackupFile Backup { get; set; }

        public RunSummary()
        {
            RestorePointMessage = "";
            Errors = new List<string>();
        }
    }

    public sealed class TweakRunner
    {
        public RunSummary Apply(IList<Tweak> tweaks, bool createRestorePoint,
            IProgress<ProgressInfo> progress, string note)
        {
            RunSummary summary = new RunSummary();
            if (tweaks == null || tweaks.Count == 0) return summary;

            if (createRestorePoint)
            {
                Report(progress, 0, tweaks.Count, "Creating a System Restore point (can take a minute)...");
                string message;
                summary.RestorePoint = RestorePoint.TryCreate(out message);
                summary.RestorePointMessage = message;
            }

            Dictionary<string, List<string>> appxMap = null;
            foreach (Tweak t in tweaks)
            {
                if (t.Kind == TweakKind.Appx)
                {
                    Report(progress, 0, tweaks.Count, "Reading installed Store apps...");
                    appxMap = AppxStore.ListInstalled();
                    break;
                }
            }

            Report(progress, 0, tweaks.Count, "Backing up current settings...");
            BackupFile backup = BackupStore.Capture(tweaks, appxMap);
            backup.Note = note == null ? "" : note;

            int done = 0;
            foreach (Tweak t in tweaks)
            {
                bool ok;
                string message;
                try
                {
                    ok = ApplyOne(t, appxMap, out message);
                }
                catch (Exception ex)
                {
                    ok = false;
                    message = ex.Message;
                }

                bool skipped = !ok && message != null &&
                    message.StartsWith("SKIP:", StringComparison.Ordinal);

                if (ok)
                {
                    summary.Success++;
                    Logger.Info("Applied: " + t.Name);
                }
                else if (skipped)
                {
                    summary.Skipped++;
                    string reason = message.Substring(5).Trim();
                    Logger.Info("Skipped: " + t.Name + " - " + reason);
                }
                else
                {
                    summary.Failed++;
                    summary.Errors.Add(t.Name + ": " + message);
                    Logger.Warn("Failed: " + t.Name + " - " + message);
                }

                Mark(backup, t, ok);
                done++;
                Report(progress, done, tweaks.Count,
                    (ok ? "Applied: " : (skipped ? "Skipped: " : "Failed: ")) + t.Name);
            }

            if (backup.Entries.Count > 0)
            {
                BackupStore.Save(backup);
            }

            summary.Backup = backup;
            return summary;
        }

        public RunSummary Revert(BackupFile backup, IProgress<ProgressInfo> progress)
        {
            RunSummary summary = new RunSummary();
            if (backup == null) return summary;

            int total = backup.Entries.Count;
            int done = 0;

            for (int i = backup.Entries.Count - 1; i >= 0; i--)
            {
                BackupEntry e = backup.Entries[i];
                if (!e.Applied)
                {
                    done++;
                    continue;
                }

                bool ok;
                string message;
                try
                {
                    ok = RevertOne(e, out message);
                }
                catch (Exception ex)
                {
                    ok = false;
                    message = ex.Message;
                }

                if (ok)
                {
                    summary.Success++;
                    e.Applied = false;
                    Logger.Info("Restored: " + Label(e));
                }
                else
                {
                    summary.Failed++;
                    summary.Errors.Add(Label(e) + ": " + message);
                    Logger.Warn("Restore failed: " + Label(e) + " - " + message);
                }

                done++;
                Report(progress, done, total, "Restoring: " + Label(e));
            }

            if (backup.Entries.Count > 0 && !string.IsNullOrEmpty(backup.Id))
            {
                bool anyLeft = false;
                foreach (BackupEntry e in backup.Entries)
                {
                    if (e.Applied) { anyLeft = true; break; }
                }
                if (!anyLeft)
                {
                    backup.RevertedUtc = DateTime.UtcNow.ToString("o", System.Globalization.CultureInfo.InvariantCulture);
                }
                try
                {
                    BackupStore.Save(backup);
                }
                catch (Exception ex)
                {
                    Logger.Warn("Could not update the backup file after restore: " + ex.Message);
                }
            }

            return summary;
        }

        private static bool ApplyOne(Tweak t, Dictionary<string, List<string>> appxMap, out string message)
        {
            message = "";

            if (t.Kind == TweakKind.Registry)
            {
                foreach (RegValue v in t.Values)
                {
                    RegistryStore.Apply(v);
                }
                return true;
            }

            if (t.Kind == TweakKind.Service)
            {
                if (!ServiceStore.Exists(t.ServiceName))
                {
                    message = "SKIP: service is not present on this Windows build";
                    return false;
                }
                if (!ServiceStore.SetStartMode(t.ServiceName, t.ServiceStart))
                {
                    message = "could not change the service start mode (protected service?)";
                    return false;
                }
                if (t.StopService)
                {
                    string status = ServiceStore.GetStatus(t.ServiceName);
                    if (status == "Running" || status == "StartPending")
                    {
                        ServiceStore.Stop(t.ServiceName);
                    }
                }
                return true;
            }

            if (t.Kind == TweakKind.Appx)
            {
                List<AppxMatch> matches = AppxStore.Match(appxMap, t.AppxPattern);
                if (matches.Count == 0)
                {
                    message = "SKIP: app is not installed";
                    return false;
                }
                string detail;
                bool ok = AppxStore.RemoveAndVerify(t.AppxPattern, out detail);
                if (!ok) message = detail;
                return ok;
            }

            if (t.Kind == TweakKind.ScheduledTask)
            {
                bool? enabled = TaskStore.GetEnabled(t.TaskPath);
                if (!enabled.HasValue)
                {
                    message = "SKIP: scheduled task is not present";
                    return false;
                }
                if (!enabled.Value) return true;
                if (!TaskStore.SetEnabled(t.TaskPath, false))
                {
                    message = "could not disable the scheduled task";
                    return false;
                }
                return true;
            }

            if (t.Kind == TweakKind.Command)
            {
                ShellResult r = Shell.Cmd(t.Command, 300000);
                if (!r.Ok)
                {
                    message = "command failed (exit " + r.ExitCode + "): " + r.Tail(200);
                    return false;
                }
                return true;
            }

            message = "unknown tweak kind";
            return false;
        }

        private static bool RevertOne(BackupEntry e, out string message)
        {
            message = "";

            if (e.Kind == "Registry")
            {
                RegSnapshot snap = new RegSnapshot();
                snap.Hive = e.Hive;
                snap.KeyPath = e.KeyPath;
                snap.ValueName = e.ValueName;
                snap.Existed = e.Existed;
                snap.ValueKind = e.ValueKind;
                snap.Data = e.Data;
                RegistryStore.Restore(snap);
                return true;
            }

            if (e.Kind == "Service")
            {
                if (string.IsNullOrEmpty(e.ServiceName) || !ServiceStore.Exists(e.ServiceName))
                {
                    message = "service no longer exists";
                    return false;
                }
                if (string.IsNullOrEmpty(e.PrevStartMode) || e.PrevStartMode == "Unknown")
                {
                    message = "previous start mode was not recorded";
                    return false;
                }
                if (!ServiceStore.SetStartMode(e.ServiceName, e.PrevStartMode))
                {
                    message = "could not restore the service start mode";
                    return false;
                }
                if (e.PrevStatus == "Running")
                {
                    ServiceStore.Start(e.ServiceName);
                }
                return true;
            }

            if (e.Kind == "Appx")
            {
                if (string.IsNullOrEmpty(e.PackageName))
                {
                    message = "no package was removed";
                    return false;
                }
                string detail;
                bool ok = AppxStore.ReRegister(e.PackageName, out detail);
                if (!ok) message = detail;
                return ok;
            }

            if (e.Kind == "ScheduledTask")
            {
                if (!TaskStore.SetEnabled(e.TaskPath, e.WasEnabled))
                {
                    message = "could not restore the scheduled task";
                    return false;
                }
                return true;
            }

            if (e.Kind == "Command")
            {
                Tweak t = Catalog.Find(e.TweakId);
                if (t == null || string.IsNullOrEmpty(t.RevertCommand))
                {
                    message = "no revert command is recorded";
                    return false;
                }
                ShellResult r = Shell.Cmd(t.RevertCommand, 300000);
                if (!r.Ok)
                {
                    message = "revert command failed: " + r.Tail(200);
                    return false;
                }
                return true;
            }

            message = "unknown entry kind: " + e.Kind;
            return false;
        }

        /// <summary>
        /// Records which backed-up entries must be undone. A tweak that reports failure may still
        /// have changed something (for example one of several registry values, or some of several
        /// Store packages), so a failed tweak is checked against the real system state before it
        /// is left out of the revert list.
        /// </summary>
        private static void Mark(BackupFile backup, Tweak t, bool applied)
        {
            Dictionary<string, List<string>> liveAppx = null;
            if (!applied && t.Kind == TweakKind.Appx)
            {
                try { liveAppx = AppxStore.ListInstalled(); }
                catch { liveAppx = null; }
            }

            bool any = false;
            foreach (BackupEntry e in backup.Entries)
            {
                if (!string.Equals(e.TweakId, t.Id, StringComparison.OrdinalIgnoreCase)) continue;

                bool entryApplied = applied;
                if (!entryApplied) entryApplied = VerifyPartial(t, e, liveAppx);
                e.Applied = entryApplied;
                if (entryApplied) any = true;
            }

            if (any && !backup.AppliedIds.Contains(t.Id))
            {
                backup.AppliedIds.Add(t.Id);
            }
        }

        private static bool VerifyPartial(Tweak t, BackupEntry e, Dictionary<string, List<string>> liveAppx)
        {
            try
            {
                switch (t.Kind)
                {
                    case TweakKind.Registry:
                        foreach (RegValue v in t.Values)
                        {
                            if (string.Equals(v.KeyPath, e.KeyPath, StringComparison.OrdinalIgnoreCase) &&
                                string.Equals(v.Name, e.ValueName, StringComparison.OrdinalIgnoreCase) &&
                                string.Equals(v.Hive.ToString(), e.Hive, StringComparison.OrdinalIgnoreCase) &&
                                RegistryStore.Matches(v))
                            {
                                return true;
                            }
                        }
                        return false;

                    case TweakKind.Service:
                        if (!ServiceStore.Exists(t.ServiceName)) return false;
                        return string.Equals(ServiceStore.GetStartMode(t.ServiceName), t.ServiceStart,
                            StringComparison.OrdinalIgnoreCase);

                    case TweakKind.Appx:
                        if (string.IsNullOrEmpty(e.PackageFullName) || liveAppx == null) return false;
                        foreach (KeyValuePair<string, List<string>> pair in liveAppx)
                        {
                            foreach (string full in pair.Value)
                            {
                                if (string.Equals(full, e.PackageFullName, StringComparison.OrdinalIgnoreCase))
                                {
                                    return false;
                                }
                            }
                        }
                        return true;

                    case TweakKind.ScheduledTask:
                        bool? enabled = TaskStore.GetEnabled(t.TaskPath);
                        return enabled.HasValue && !enabled.Value;

                    case TweakKind.Command:
                        // A failed command may still have changed something; keep the revert available.
                        return true;
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("Could not verify partial state for " + t.Id + ": " + ex.Message);
            }
            return false;
        }

        private static string Label(BackupEntry e)
        {
            Tweak t = Catalog.Find(e.TweakId);
            string name = t != null ? t.Name : e.TweakId;
            if (e.Kind == "Registry")
            {
                string valueName = string.IsNullOrEmpty(e.ValueName) ? "(default)" : e.ValueName;
                return name + " [" + valueName + "]";
            }
            if (e.Kind == "Service") return name + " [" + e.ServiceName + "]";
            if (e.Kind == "Appx") return name + " [" + e.PackageName + "]";
            if (e.Kind == "ScheduledTask") return name;
            return name;
        }

        private static void Report(IProgress<ProgressInfo> progress, int done, int total, string message)
        {
            if (progress == null) return;
            ProgressInfo info = new ProgressInfo();
            info.Done = done;
            info.Total = total;
            info.Message = message;
            progress.Report(info);
        }
    }
}
