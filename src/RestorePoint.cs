using System;

namespace LeanWin
{
    public static class RestorePoint
    {
        /// <summary>
        /// Creates a System Restore checkpoint. If System Protection is off we try to
        /// enable it first. Never throws: a missing restore point is a warning, not a crash.
        /// </summary>
        public static bool TryCreate(out string message)
        {
            Logger.Info("Creating a System Restore point...");

            string script =
                "$ErrorActionPreference = 'Stop'; " +
                "try { " +
                "  Checkpoint-Computer -Description 'LeanWin' -RestorePointType 'MODIFY_SETTINGS' -ErrorAction Stop; " +
                "  'OK' " +
                "} catch { " +
                "  try { " +
                "    Enable-ComputerRestore -Drive ($env:SystemDrive + '\\') -ErrorAction Stop; " +
                "    Checkpoint-Computer -Description 'LeanWin' -RestorePointType 'MODIFY_SETTINGS' -ErrorAction Stop; " +
                "    'OK-AFTER-ENABLE' " +
                "  } catch { " +
                "    'FAIL: ' + $_.Exception.Message " +
                "  } " +
                "}";

            ShellResult r = Shell.PowerShell(script, 300000);
            string output = r.Combined;

            if (output.IndexOf("OK", StringComparison.Ordinal) >= 0)
            {
                message = output.IndexOf("OK-AFTER-ENABLE", StringComparison.Ordinal) >= 0
                    ? "System Protection was enabled and a restore point was created."
                    : "Restore point created.";
                Logger.Info(message);
                return true;
            }

            message = "Restore point was not created. " + output;
            if (message.Length > 600) message = message.Substring(0, 600);
            Logger.Warn(message);
            return false;
        }
    }
}
