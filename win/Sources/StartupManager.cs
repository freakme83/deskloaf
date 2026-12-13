using System;
using System.IO;
using Microsoft.Win32;

namespace DeskLoafWin
{
    public static class StartupManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static string ValueName(string characterId)
        {
            string safe = string.IsNullOrEmpty(characterId) ? "default" : Sanitize(characterId);
            return "DeskLoaf-" + safe;
        }

        public static string BuildCommand(string exePath, string characterId)
        {
            string fullExe = Path.GetFullPath(exePath);
            string safeId = string.IsNullOrEmpty(characterId) ? "default" : Sanitize(characterId);
            return string.Format("\"{0}\" --character-id {1}", fullExe, safeId);
        }

        public static bool IsEnabled(string characterId, string exePath)
        {
            try
            {
                if (string.IsNullOrEmpty(exePath))
                {
                    return false;
                }
                string fullExe = Path.GetFullPath(exePath);
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null)
                    {
                        return false;
                    }
                    string val = key.GetValue(ValueName(characterId)) as string;
                    if (string.IsNullOrEmpty(val))
                    {
                        return false;
                    }
                    return val.IndexOf(fullExe, StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetEnabled(string characterId, string exePath, bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null)
                    {
                        return false;
                    }
                    string name = ValueName(characterId);
                    if (enabled)
                    {
                        if (string.IsNullOrEmpty(exePath))
                        {
                            return false;
                        }
                        key.SetValue(name, BuildCommand(exePath, characterId), RegistryValueKind.String);
                    }
                    else
                    {
                        if (key.GetValue(name) != null)
                        {
                            key.DeleteValue(name, false);
                        }
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static string Sanitize(string raw)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            char[] chars = raw.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (Array.IndexOf(invalid, chars[i]) >= 0)
                {
                    chars[i] = '_';
                }
            }
            return new string(chars);
        }
    }
}
