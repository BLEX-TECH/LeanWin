using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;

namespace LeanWin
{
    public sealed class MemProcess
    {
        public string Name { get; set; }
        public double RamMb { get; set; }

        public MemProcess()
        {
            Name = "";
        }
    }

    public sealed class StartupEntry
    {
        public string Name { get; set; }
        public string Command { get; set; }
        public string Location { get; set; }

        public StartupEntry()
        {
            Name = "";
            Command = "";
            Location = "";
        }
    }

    public sealed class SystemSnapshot
    {
        public int Processes { get; set; }
        public double RamUsedGb { get; set; }
        public double RamTotalGb { get; set; }
        public string WindowsName { get; set; }
        public string WindowsBuild { get; set; }
        public List<MemProcess> TopProcesses { get; set; }

        public SystemSnapshot()
        {
            WindowsName = "Windows";
            WindowsBuild = "";
            TopProcesses = new List<MemProcess>();
        }
    }

    public static class SystemInfo
    {
        private static string _windowsShort;

        public static bool IsAdmin
        {
            get
            {
                try
                {
                    using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                    {
                        WindowsPrincipal principal = new WindowsPrincipal(identity);
                        return principal.IsInRole(WindowsBuiltInRole.Administrator);
                    }
                }
                catch
                {
                    return false;
                }
            }
        }

        public static string WindowsShort
        {
            get
            {
                if (_windowsShort == null)
                {
                    SystemSnapshot s = Capture(false);
                    _windowsShort = s.WindowsName + " (build " + s.WindowsBuild + ")";
                }
                return _windowsShort;
            }
        }

        public static SystemSnapshot Capture()
        {
            return Capture(true);
        }

        public static SystemSnapshot Capture(bool includeProcesses)
        {
            SystemSnapshot snap = new SystemSnapshot();
            ReadWindows(snap);
            ReadMemory(snap);

            if (includeProcesses)
            {
                Process[] all = null;
                try
                {
                    all = Process.GetProcesses();
                    snap.Processes = all.Length;

                    List<MemProcess> list = new List<MemProcess>();
                    foreach (Process p in all)
                    {
                        try
                        {
                            MemProcess mp = new MemProcess();
                            mp.Name = p.ProcessName;
                            mp.RamMb = p.WorkingSet64 / 1048576.0;
                            list.Add(mp);
                        }
                        catch
                        {
                            // Some protected system processes deny access.
                        }
                    }

                    list.Sort(delegate(MemProcess a, MemProcess b)
                    {
                        return b.RamMb.CompareTo(a.RamMb);
                    });

                    for (int i = 0; i < list.Count && i < 8; i++) snap.TopProcesses.Add(list[i]);
                }
                catch (Exception ex)
                {
                    Logger.Warn("Could not enumerate processes: " + ex.Message);
                }
                finally
                {
                    if (all != null)
                    {
                        foreach (Process p in all)
                        {
                            try { p.Dispose(); } catch { }
                        }
                    }
                }
            }

            return snap;
        }

        private static void ReadWindows(SystemSnapshot snap)
        {
            string product = "";
            string display = "";
            string build = "";
            string ubr = "";

            try
            {
                RegistryView view = Environment.Is64BitOperatingSystem
                    ? RegistryView.Registry64
                    : RegistryView.Registry32;

                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                {
                    using (RegistryKey key = baseKey.OpenSubKey(
                        "SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", false))
                    {
                        if (key != null)
                        {
                            product = Convert.ToString(key.GetValue("ProductName"));
                            display = Convert.ToString(key.GetValue("DisplayVersion"));
                            build = Convert.ToString(key.GetValue("CurrentBuildNumber"));
                            ubr = Convert.ToString(key.GetValue("UBR"));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("Could not read Windows version: " + ex.Message);
            }

            int buildNumber = 0;
            int.TryParse(build, out buildNumber);
            if (buildNumber >= 22000 && product.IndexOf("Windows 10", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                product = product.Replace("Windows 10", "Windows 11");
            }

            if (product.Length == 0) product = "Windows";
            if (display.Length > 0) product = product + " " + display;

            snap.WindowsName = product.Trim();
            snap.WindowsBuild = build.Length == 0
                ? "unknown"
                : (ubr.Length > 0 ? build + "." + ubr : build);
        }

        private static void ReadMemory(SystemSnapshot snap)
        {
            try
            {
                MEMORYSTATUSEX mem = new MEMORYSTATUSEX();
                mem.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
                if (GlobalMemoryStatusEx(mem))
                {
                    snap.RamTotalGb = mem.ullTotalPhys / 1073741824.0;
                    snap.RamUsedGb = (mem.ullTotalPhys - mem.ullAvailPhys) / 1073741824.0;
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("Could not read memory status: " + ex.Message);
            }
        }

        public static List<StartupEntry> GetStartupEntries()
        {
            List<StartupEntry> list = new List<StartupEntry>();
            AddRunKey(list, RegistryHive.CurrentUser,
                "Software\\Microsoft\\Windows\\CurrentVersion\\Run", "HKCU\\Run");
            AddRunKey(list, RegistryHive.LocalMachine,
                "Software\\Microsoft\\Windows\\CurrentVersion\\Run", "HKLM\\Run");
            AddRunKey(list, RegistryHive.LocalMachine,
                "Software\\WOW6432Node\\Microsoft\\Windows\\CurrentVersion\\Run", "HKLM\\Run (32-bit)");
            AddStartupFolder(list,
                Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Startup folder (user)");
            AddStartupFolder(list,
                Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), "Startup folder (all users)");
            return list;
        }

        private static void AddRunKey(List<StartupEntry> list, RegistryHive hive, string path, string label)
        {
            try
            {
                using (RegistryKey baseKey = RegistryStore.OpenBase(hive))
                {
                    using (RegistryKey key = baseKey.OpenSubKey(path, false))
                    {
                        if (key == null) return;
                        foreach (string valueName in key.GetValueNames())
                        {
                            object value = key.GetValue(valueName);
                            if (value == null || valueName.Length == 0) continue;

                            StartupEntry e = new StartupEntry();
                            e.Name = valueName;
                            e.Command = Convert.ToString(value);
                            e.Location = label;
                            list.Add(e);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("Could not read startup key " + label + ": " + ex.Message);
            }
        }

        private static void AddStartupFolder(List<StartupEntry> list, string folder, string label)
        {
            try
            {
                if (string.IsNullOrEmpty(folder) || !System.IO.Directory.Exists(folder)) return;
                foreach (string file in System.IO.Directory.GetFiles(folder))
                {
                    string name = System.IO.Path.GetFileName(file);
                    if (string.Equals(name, "desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;

                    try
                    {
                        System.IO.FileAttributes attributes = System.IO.File.GetAttributes(file);
                        if ((attributes & System.IO.FileAttributes.Hidden) != 0) continue;
                    }
                    catch
                    {
                        // If attributes cannot be read, still show the entry.
                    }

                    StartupEntry e = new StartupEntry();
                    e.Name = name;
                    e.Command = file;
                    e.Location = label;
                    list.Add(e);
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("Could not read startup folder " + label + ": " + ex.Message);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private sealed class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);
    }
}
