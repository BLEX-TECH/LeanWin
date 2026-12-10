using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace LeanWin
{
    [DataContract]
    public sealed class BackupEntry
    {
        [DataMember] public string TweakId { get; set; }
        [DataMember] public string Kind { get; set; }
        [DataMember] public bool Applied { get; set; }

        [DataMember] public string Hive { get; set; }
        [DataMember] public string KeyPath { get; set; }
        [DataMember] public string ValueName { get; set; }
        [DataMember] public bool Existed { get; set; }
        [DataMember] public string ValueKind { get; set; }
        [DataMember] public string Data { get; set; }

        [DataMember] public string ServiceName { get; set; }
        [DataMember] public string PrevStartMode { get; set; }
        [DataMember] public string PrevStatus { get; set; }

        [DataMember] public string PackageName { get; set; }
        [DataMember] public string PackageFullName { get; set; }

        [DataMember] public string TaskPath { get; set; }
        [DataMember] public bool WasEnabled { get; set; }

        public BackupEntry()
        {
            TweakId = "";
            Kind = "";
            Hive = "";
            KeyPath = "";
            ValueName = "";
            ValueKind = "";
            Data = "";
            ServiceName = "";
            PrevStartMode = "";
            PrevStatus = "";
            PackageName = "";
            PackageFullName = "";
            TaskPath = "";
        }
    }

    [DataContract]
    public sealed class BackupFile
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string CreatedUtc { get; set; }
        [DataMember] public string RevertedUtc { get; set; }
        [DataMember] public string Windows { get; set; }
        [DataMember] public string Note { get; set; }
        [DataMember] public List<BackupEntry> Entries { get; set; }
        [DataMember] public List<string> AppliedIds { get; set; }

        public BackupFile()
        {
            Id = "";
            CreatedUtc = "";
            RevertedUtc = "";
            Windows = "";
            Note = "";
            Entries = new List<BackupEntry>();
            AppliedIds = new List<string>();
        }

        public DateTime CreatedLocal
        {
            get
            {
                DateTime parsed;
                if (DateTime.TryParse(CreatedUtc, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out parsed))
                {
                    return parsed.ToLocalTime();
                }
                return DateTime.MinValue;
            }
        }

        public int AppliedCount
        {
            get
            {
                int n = 0;
                foreach (BackupEntry e in Entries) if (e.Applied) n++;
                return n;
            }
        }

        public bool IsReverted
        {
            get { return !string.IsNullOrEmpty(RevertedUtc); }
        }
    }

    public static class BackupStore
    {
        public static string BackupDir
        {
            get { return Path.Combine(Logger.RootDir, "backups"); }
        }

        public static BackupFile Capture(IList<Tweak> tweaks, Dictionary<string, List<string>> appxMap)
        {
            BackupFile file = new BackupFile();
            file.Id = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
            file.CreatedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
            file.Windows = SystemInfo.WindowsShort;

            foreach (Tweak t in tweaks)
            {
                switch (t.Kind)
                {
                    case TweakKind.Registry:
                        foreach (RegValue v in t.Values)
                        {
                            RegSnapshot snap = RegistryStore.Capture(v);
                            BackupEntry e = new BackupEntry();
                            e.TweakId = t.Id;
                            e.Kind = "Registry";
                            e.Hive = snap.Hive;
                            e.KeyPath = snap.KeyPath;
                            e.ValueName = snap.ValueName;
                            e.Existed = snap.Existed;
                            e.ValueKind = snap.ValueKind;
                            e.Data = snap.Data;
                            file.Entries.Add(e);
                        }
                        break;

                    case TweakKind.Service:
                        BackupEntry svc = new BackupEntry();
                        svc.TweakId = t.Id;
                        svc.Kind = "Service";
                        svc.ServiceName = t.ServiceName;
                        svc.PrevStartMode = ServiceStore.GetStartMode(t.ServiceName);
                        svc.PrevStatus = ServiceStore.GetStatus(t.ServiceName);
                        file.Entries.Add(svc);
                        break;

                    case TweakKind.Appx:
                        List<AppxMatch> matches = AppxStore.Match(appxMap, t.AppxPattern);
                        if (matches.Count == 0)
                        {
                            BackupEntry missing = new BackupEntry();
                            missing.TweakId = t.Id;
                            missing.Kind = "Appx";
                            missing.PackageName = "";
                            missing.PackageFullName = "";
                            file.Entries.Add(missing);
                        }
                        else
                        {
                            foreach (AppxMatch m in matches)
                            {
                                BackupEntry e = new BackupEntry();
                                e.TweakId = t.Id;
                                e.Kind = "Appx";
                                e.PackageName = m.Name;
                                e.PackageFullName = m.FullName;
                                file.Entries.Add(e);
                            }
                        }
                        break;

                    case TweakKind.ScheduledTask:
                        BackupEntry task = new BackupEntry();
                        task.TweakId = t.Id;
                        task.Kind = "ScheduledTask";
                        task.TaskPath = t.TaskPath;
                        bool? enabled = TaskStore.GetEnabled(t.TaskPath);
                        task.WasEnabled = enabled.HasValue ? enabled.Value : true;
                        file.Entries.Add(task);
                        break;

                    case TweakKind.Command:
                        BackupEntry cmd = new BackupEntry();
                        cmd.TweakId = t.Id;
                        cmd.Kind = "Command";
                        file.Entries.Add(cmd);
                        break;
                }
            }

            return file;
        }

        public static string Save(BackupFile file)
        {
            Directory.CreateDirectory(BackupDir);
            DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(BackupFile));
            string jsonPath = Path.Combine(BackupDir, "backup-" + file.Id + ".json");

            using (MemoryStream stream = new MemoryStream())
            {
                ser.WriteObject(stream, file);
                string json = Encoding.UTF8.GetString(stream.ToArray());
                File.WriteAllText(jsonPath, json);
            }

            WriteSummary(file, jsonPath);
            Logger.Info("Backup saved: " + jsonPath);
            return jsonPath;
        }

        public static List<BackupFile> List()
        {
            List<BackupFile> list = new List<BackupFile>();
            if (!Directory.Exists(BackupDir)) return list;

            DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(BackupFile));
            foreach (string path in Directory.GetFiles(BackupDir, "backup-*.json"))
            {
                try
                {
                    using (FileStream stream = File.OpenRead(path))
                    {
                        BackupFile f = (BackupFile)ser.ReadObject(stream);
                        if (f != null)
                        {
                            if (f.Entries == null) f.Entries = new List<BackupEntry>();
                            if (f.AppliedIds == null) f.AppliedIds = new List<string>();
                            if (f.Id == null) f.Id = "";
                            if (f.CreatedUtc == null) f.CreatedUtc = "";
                            if (f.RevertedUtc == null) f.RevertedUtc = "";
                            if (f.Windows == null) f.Windows = "";
                            if (f.Note == null) f.Note = "";
                            foreach (BackupEntry e in f.Entries)
                            {
                                if (e.TweakId == null) e.TweakId = "";
                                if (e.Kind == null) e.Kind = "";
                                if (e.Hive == null) e.Hive = "";
                                if (e.KeyPath == null) e.KeyPath = "";
                                if (e.ValueName == null) e.ValueName = "";
                                if (e.ValueKind == null) e.ValueKind = "";
                                if (e.Data == null) e.Data = "";
                                if (e.ServiceName == null) e.ServiceName = "";
                                if (e.PrevStartMode == null) e.PrevStartMode = "";
                                if (e.PrevStatus == null) e.PrevStatus = "";
                                if (e.PackageName == null) e.PackageName = "";
                                if (e.PackageFullName == null) e.PackageFullName = "";
                                if (e.TaskPath == null) e.TaskPath = "";
                            }
                            list.Add(f);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.Warn("Could not read backup " + path + ": " + ex.Message);
                }
            }

            list.Sort(delegate(BackupFile a, BackupFile b)
            {
                return string.CompareOrdinal(b.CreatedUtc, a.CreatedUtc);
            });
            return list;
        }

        public static BackupFile Latest()
        {
            List<BackupFile> all = List();
            return all.Count > 0 ? all[0] : null;
        }

        private static void WriteSummary(BackupFile file, string jsonPath)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("LeanWin backup");
                sb.AppendLine("Created (UTC): " + file.CreatedUtc);
                if (file.IsReverted) sb.AppendLine("Reverted (UTC): " + file.RevertedUtc);
                sb.AppendLine("Windows:       " + file.Windows);
                sb.AppendLine("Note:          " + file.Note);
                sb.AppendLine("Entries:       " + file.Entries.Count);
                sb.AppendLine();
                sb.AppendLine("Use the LeanWin app (Backups tab) to restore this session.");
                sb.AppendLine("You can also copy individual values back manually.");
                sb.AppendLine();

                foreach (BackupEntry e in file.Entries)
                {
                    Tweak t = Catalog.Find(e.TweakId);
                    string name = t != null ? t.Name : e.TweakId;
                    sb.AppendLine("[" + (e.Applied ? "applied" : "not applied") + "] " + name);

                    if (e.Kind == "Registry")
                    {
                        string valueName = string.IsNullOrEmpty(e.ValueName) ? "(default)" : e.ValueName;
                        sb.AppendLine("    " + e.Hive + "\\" + e.KeyPath + "  ->  " + valueName +
                            (e.Existed ? "   (previous value backed up)" : "   (value did not exist)"));
                    }
                    else if (e.Kind == "Service")
                    {
                        sb.AppendLine("    service " + e.ServiceName + "  was " + e.PrevStartMode +
                            " / " + e.PrevStatus);
                    }
                    else if (e.Kind == "Appx")
                    {
                        sb.AppendLine("    package " + e.PackageFullName);
                    }
                    else if (e.Kind == "ScheduledTask")
                    {
                        sb.AppendLine("    task " + e.TaskPath + "  was " +
                            (e.WasEnabled ? "enabled" : "disabled"));
                    }
                    else if (e.Kind == "Command")
                    {
                        sb.AppendLine("    command change (revert command recorded in the catalog)");
                    }
                    sb.AppendLine();
                }

                File.WriteAllText(Path.ChangeExtension(jsonPath, ".txt"), sb.ToString());
            }
            catch (Exception ex)
            {
                Logger.Warn("Could not write backup summary: " + ex.Message);
            }
        }
    }
}
