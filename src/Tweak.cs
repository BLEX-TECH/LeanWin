using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace LeanWin
{
    public enum RiskLevel
    {
        Safe = 0,
        Moderate = 1,
        Advanced = 2
    }

    public enum TweakKind
    {
        Registry = 0,
        Service = 1,
        Appx = 2,
        ScheduledTask = 3,
        Command = 4
    }

    /// <summary>A single registry value that a tweak writes.</summary>
    public sealed class RegValue
    {
        public RegistryHive Hive { get; set; }
        public string KeyPath { get; set; }
        public string Name { get; set; }
        public object Value { get; set; }
        public RegistryValueKind Kind { get; set; }

        public RegValue()
        {
            KeyPath = "";
            Name = "";
            Kind = RegistryValueKind.DWord;
        }

        public RegValue(RegistryHive hive, string keyPath, string name, object value, RegistryValueKind kind)
        {
            Hive = hive;
            KeyPath = keyPath;
            Name = name;
            Value = value;
            Kind = kind;
        }

        public string HiveName
        {
            get
            {
                if (Hive == RegistryHive.LocalMachine) return "HKLM";
                if (Hive == RegistryHive.CurrentUser) return "HKCU";
                return Hive.ToString();
            }
        }

        public string DisplayPath
        {
            get { return HiveName + "\\" + KeyPath; }
        }

        public string DisplayName
        {
            get { return string.IsNullOrEmpty(Name) ? "(default)" : Name; }
        }

        public string DisplayValue
        {
            get
            {
                if (Value == null) return "(none)";
                string[] multi = Value as string[];
                if (multi != null) return "[" + string.Join(", ", multi) + "]";
                byte[] bin = Value as byte[];
                if (bin != null) return "0x" + BitConverter.ToString(bin).Replace("-", "");
                return Convert.ToString(Value);
            }
        }
    }

    /// <summary>One reversible change that LeanWin can apply.</summary>
    public sealed class Tweak
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public RiskLevel Risk { get; set; }
        public bool DefaultOn { get; set; }
        public TweakKind Kind { get; set; }

        // Registry
        public List<RegValue> Values { get; set; }

        // Service
        public string ServiceName { get; set; }
        public string ServiceStart { get; set; }
        public bool StopService { get; set; }

        // Store app
        public string AppxPattern { get; set; }

        // Scheduled task
        public string TaskPath { get; set; }

        // Command
        public string Command { get; set; }
        public string RevertCommand { get; set; }
        public string RevertNote { get; set; }

        public Tweak()
        {
            Id = "";
            Name = "";
            Category = "General";
            Description = "";
            Values = new List<RegValue>();
            ServiceName = "";
            ServiceStart = "Disabled";
            StopService = true;
            AppxPattern = "";
            TaskPath = "";
            Command = "";
            RevertCommand = "";
            RevertNote = "";
        }

        public string RiskLabel
        {
            get
            {
                switch (Risk)
                {
                    case RiskLevel.Safe: return "SAFE";
                    case RiskLevel.Moderate: return "MODERATE";
                    default: return "ADVANCED";
                }
            }
        }

        public string KindLabel
        {
            get
            {
                switch (Kind)
                {
                    case TweakKind.Registry: return "Registry value";
                    case TweakKind.Service: return "Windows service";
                    case TweakKind.Appx: return "Store app";
                    case TweakKind.ScheduledTask: return "Scheduled task";
                    default: return "System command";
                }
            }
        }
    }

    public sealed class ProgressInfo
    {
        public int Done { get; set; }
        public int Total { get; set; }
        public string Message { get; set; }

        public ProgressInfo()
        {
            Message = "";
        }
    }
}
