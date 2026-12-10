using System;
using System.Globalization;
using Microsoft.Win32;

namespace LeanWin
{
    /// <summary>A captured copy of one registry value, used to undo a change.</summary>
    public sealed class RegSnapshot
    {
        public string Hive { get; set; }
        public string KeyPath { get; set; }
        public string ValueName { get; set; }
        public bool Existed { get; set; }
        public string ValueKind { get; set; }
        public string Data { get; set; }

        public RegSnapshot()
        {
            Hive = "";
            KeyPath = "";
            ValueName = "";
            ValueKind = "";
            Data = "";
        }
    }

    public static class RegistryStore
    {
        private static readonly RegistryView View =
            Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Registry32;

        public static RegistryKey OpenBase(RegistryHive hive)
        {
            return RegistryKey.OpenBaseKey(hive, View);
        }

        public static RegSnapshot Capture(RegValue v)
        {
            RegSnapshot s = new RegSnapshot();
            s.Hive = v.Hive.ToString();
            s.KeyPath = v.KeyPath;
            s.ValueName = v.Name;

            using (RegistryKey baseKey = OpenBase(v.Hive))
            {
                using (RegistryKey key = baseKey.OpenSubKey(v.KeyPath, false))
                {
                    if (key == null)
                    {
                        s.Existed = false;
                        return s;
                    }

                    bool found = false;
                    string[] names = key.GetValueNames();
                    foreach (string n in names)
                    {
                        if (string.Equals(n, v.Name, StringComparison.OrdinalIgnoreCase))
                        {
                            found = true;
                            break;
                        }
                    }

                    if (!found)
                    {
                        s.Existed = false;
                        return s;
                    }

                    RegistryValueKind kind = key.GetValueKind(v.Name);
                    object value = key.GetValue(v.Name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    s.Existed = true;
                    s.ValueKind = kind.ToString();
                    s.Data = Encode(value, kind);
                }
            }
            return s;
        }

        public static void Apply(RegValue v)
        {
            using (RegistryKey baseKey = OpenBase(v.Hive))
            {
                using (RegistryKey key = baseKey.CreateSubKey(v.KeyPath))
                {
                    if (key == null)
                    {
                        throw new InvalidOperationException("Could not open registry key " + v.DisplayPath);
                    }
                    key.SetValue(v.Name, v.Value, v.Kind);
                }
            }
        }

        /// <summary>True when the registry value currently holds exactly what Apply(v) would set.</summary>
        public static bool Matches(RegValue v)
        {
            RegSnapshot s = Capture(v);
            if (!s.Existed) return false;
            if (!string.Equals(s.ValueKind, v.Kind.ToString(), StringComparison.OrdinalIgnoreCase)) return false;
            return string.Equals(s.Data, Encode(v.Value, v.Kind), StringComparison.Ordinal);
        }

        public static void Restore(RegSnapshot s)
        {
            if (string.IsNullOrEmpty(s.Hive)) return;
            RegistryHive hive = (RegistryHive)Enum.Parse(typeof(RegistryHive), s.Hive);
            using (RegistryKey baseKey = OpenBase(hive))
            {
                if (s.Existed)
                {
                    using (RegistryKey key = baseKey.CreateSubKey(s.KeyPath))
                    {
                        if (key == null)
                        {
                            throw new InvalidOperationException("Could not reopen " + s.KeyPath);
                        }
                        object value = Decode(s.Data, s.ValueKind);
                        RegistryValueKind kind = (RegistryValueKind)Enum.Parse(typeof(RegistryValueKind), s.ValueKind);
                        key.SetValue(s.ValueName, value, kind);
                    }
                }
                else
                {
                    using (RegistryKey key = baseKey.OpenSubKey(s.KeyPath, true))
                    {
                        if (key != null)
                        {
                            key.DeleteValue(s.ValueName, false);
                        }
                    }
                }
            }
        }

        public static string Encode(object value, RegistryValueKind kind)
        {
            if (value == null) return "";
            switch (kind)
            {
                case RegistryValueKind.Binary:
                    return Convert.ToBase64String((byte[])value);
                case RegistryValueKind.MultiString:
                    return string.Join("\n", (string[])value);
                case RegistryValueKind.DWord:
                case RegistryValueKind.QWord:
                    return Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                default:
                    return Convert.ToString(value, CultureInfo.InvariantCulture);
            }
        }

        public static object Decode(string data, string kindName)
        {
            RegistryValueKind kind;
            try
            {
                kind = (RegistryValueKind)Enum.Parse(typeof(RegistryValueKind), kindName);
            }
            catch
            {
                kind = RegistryValueKind.String;
            }

            switch (kind)
            {
                case RegistryValueKind.Binary:
                    return string.IsNullOrEmpty(data) ? new byte[0] : Convert.FromBase64String(data);
                case RegistryValueKind.MultiString:
                    return string.IsNullOrEmpty(data)
                        ? new string[0]
                        : data.Split(new string[] { "\n" }, StringSplitOptions.None);
                case RegistryValueKind.DWord:
                    return (int)long.Parse(data, CultureInfo.InvariantCulture);
                case RegistryValueKind.QWord:
                    return long.Parse(data, CultureInfo.InvariantCulture);
                default:
                    return data;
            }
        }

        public static string Describe(RegValue v)
        {
            string kind;
            switch (v.Kind)
            {
                case RegistryValueKind.DWord: kind = "DWORD"; break;
                case RegistryValueKind.QWord: kind = "QWORD"; break;
                case RegistryValueKind.String: kind = "String"; break;
                case RegistryValueKind.ExpandString: kind = "ExpandString"; break;
                case RegistryValueKind.MultiString: kind = "MultiString"; break;
                case RegistryValueKind.Binary: kind = "Binary"; break;
                default: kind = v.Kind.ToString(); break;
            }
            return v.DisplayPath + "\r\n    " + v.DisplayName + " = " + v.DisplayValue + "   (" + kind + ")";
        }
    }
}
