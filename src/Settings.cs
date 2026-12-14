using System;
using System.Collections.Generic;
using System.IO;

namespace TimeZoneConverter
{
    /// <summary>Tiny key=value settings file in %APPDATA%\TimeZoneConverter\settings.ini.</summary>
    public class Settings
    {
        public bool AutoDetect = true;         // follow Windows' timezone
        public string ManualZoneId = null;     // used when AutoDetect is false
        public string FallbackZoneId = "UTC";  // assumed when the text names no zone
        public bool AlwaysOnTop = false;
        public bool ReadClipboard = true;      // prefill from clipboard on start
        public bool DarkMode = true;           // dark theme is the default

        static string FilePath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                    "TimeZoneConverter", "settings.ini");
            }
        }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('=');
                    if (i > 0) d[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
                }
                string v;
                if (d.TryGetValue("AutoDetect", out v)) s.AutoDetect = v != "0";
                if (d.TryGetValue("ManualZoneId", out v) && v.Length > 0) s.ManualZoneId = v;
                if (d.TryGetValue("FallbackZoneId", out v) && v.Length > 0) s.FallbackZoneId = v;
                if (d.TryGetValue("AlwaysOnTop", out v)) s.AlwaysOnTop = v == "1";
                if (d.TryGetValue("ReadClipboard", out v)) s.ReadClipboard = v != "0";
                if (d.TryGetValue("DarkMode", out v)) s.DarkMode = v != "0";
            }
            catch (Exception) { }
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllLines(FilePath, new[]
                {
                    "AutoDetect=" + (AutoDetect ? "1" : "0"),
                    "ManualZoneId=" + (ManualZoneId ?? ""),
                    "FallbackZoneId=" + (FallbackZoneId ?? "UTC"),
                    "AlwaysOnTop=" + (AlwaysOnTop ? "1" : "0"),
                    "ReadClipboard=" + (ReadClipboard ? "1" : "0"),
                    "DarkMode=" + (DarkMode ? "1" : "0"),
                });
            }
            catch (Exception) { }
        }
    }
}
