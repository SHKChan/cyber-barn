using System;
using System.Diagnostics;
using Microsoft.Win32;

namespace CyberBarn
{
    /// <summary>
    /// Start with Windows via the per-user Run key (HKCU, no admin rights needed).
    /// The registry itself is the source of truth, so the toggle also reflects changes
    /// made in Task Manager → Startup apps.
    /// </summary>
    public static class AutoStart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "CyberBarn";

        private static string ExePath
        {
            get
            {
                try { return Process.GetCurrentProcess().MainModule.FileName; }
                catch { return System.Reflection.Assembly.GetExecutingAssembly().Location; }
            }
        }

        private static string Command { get { return "\"" + ExePath + "\""; } }

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    return k != null && !string.IsNullOrEmpty(k.GetValue(ValueName) as string);
                }
            }
            catch { return false; }
        }

        /// <summary>Returns null on success, otherwise an error message.</summary>
        public static string SetEnabled(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (k == null) return "无法打开注册表启动项";
                    if (on) k.SetValue(ValueName, Command, RegistryValueKind.String);
                    else if (k.GetValue(ValueName) != null) k.DeleteValue(ValueName, false);
                }
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        /// <summary>If enabled but the exe was moved (e.g. a new dist folder), point the entry at this copy.</summary>
        public static void RepairPathIfEnabled()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    string cur = k.GetValue(ValueName) as string;
                    if (!string.IsNullOrEmpty(cur) && !string.Equals(cur, Command, StringComparison.OrdinalIgnoreCase))
                        k.SetValue(ValueName, Command, RegistryValueKind.String);
                }
            }
            catch { }
        }
    }
}
