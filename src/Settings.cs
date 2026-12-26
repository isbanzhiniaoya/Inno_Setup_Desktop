using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace OneClickPackager
{
    public class BuilderSettings
    {
        public string AppName = "";
        public string AppVersion = "1.0.0";
        public string Publisher = "";
        public string Copyright = "";
        public string SourceDir = "";
        public string MainExe = "";
        public string OutputDir = "";
        public string IconPath = "";
        public string IsccPath = "";
        public string AppId = "";
        public bool DesktopShortcut = true;
        public bool LaunchAfterInstall = true;
        public bool RequireAdmin = false;
        public bool ExcludeDoNotShip = true;
        public string CustomExcludes = "";

        public static BuilderSettings CreateDefault()
        {
            BuilderSettings settings = new BuilderSettings();
            settings.AppId = NewAppId();
            return settings;
        }

        public static string NewAppId()
        {
            return "{" + Guid.NewGuid().ToString().ToUpperInvariant() + "}";
        }

        public static BuilderSettings Load(string path)
        {
            BuilderSettings settings = CreateDefault();
            if (!File.Exists(path))
            {
                return settings;
            }

            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                foreach (string rawLine in lines)
                {
                    string line = rawLine;
                    if (line == null)
                    {
                        continue;
                    }
                    int equals = line.IndexOf('=');
                    if (equals <= 0)
                    {
                        continue;
                    }
                    string key = line.Substring(0, equals).Trim();
                    string value = line.Substring(equals + 1);
                    switch (key)
                    {
                        case "AppName": settings.AppName = value; break;
                        case "AppVersion": settings.AppVersion = value; break;
                        case "Publisher": settings.Publisher = value; break;
                        case "Copyright": settings.Copyright = value; break;
                        case "SourceDir": settings.SourceDir = value; break;
                        case "MainExe": settings.MainExe = value; break;
                        case "OutputDir": settings.OutputDir = value; break;
                        case "IconPath": settings.IconPath = value; break;
                        case "IsccPath": settings.IsccPath = value; break;
                        case "AppId": settings.AppId = value; break;
                        case "DesktopShortcut": settings.DesktopShortcut = ParseBool(value, true); break;
                        case "LaunchAfterInstall": settings.LaunchAfterInstall = ParseBool(value, true); break;
                        case "RequireAdmin": settings.RequireAdmin = ParseBool(value, false); break;
                        case "ExcludeDoNotShip": settings.ExcludeDoNotShip = ParseBool(value, true); break;
                        case "CustomExcludes": settings.CustomExcludes = value; break;
                    }
                }
            }
            catch
            {
                // A damaged local settings file should not prevent the window from opening.
            }

            return settings;
        }

        public void Save(string path)
        {
            string[] lines = new string[]
            {
                "AppName=" + SafeLine(AppName),
                "AppVersion=" + SafeLine(AppVersion),
                "Publisher=" + SafeLine(Publisher),
                "Copyright=" + SafeLine(Copyright),
                "SourceDir=" + SafeLine(SourceDir),
                "MainExe=" + SafeLine(MainExe),
                "OutputDir=" + SafeLine(OutputDir),
                "IconPath=" + SafeLine(IconPath),
                "IsccPath=" + SafeLine(IsccPath),
                "AppId=" + SafeLine(AppId),
                "DesktopShortcut=" + (DesktopShortcut ? "1" : "0"),
                "LaunchAfterInstall=" + (LaunchAfterInstall ? "1" : "0"),
                "RequireAdmin=" + (RequireAdmin ? "1" : "0"),
                "ExcludeDoNotShip=" + (ExcludeDoNotShip ? "1" : "0"),
                "CustomExcludes=" + SafeLine(CustomExcludes)
            };
            File.WriteAllLines(path, lines, new UTF8Encoding(false));
        }

        private static string SafeLine(string value)
        {
            if (value == null)
            {
                return "";
            }
            return value.Replace("\r", " ").Replace("\n", " ").Trim();
        }

        private static bool ParseBool(string value, bool fallback)
        {
            if (string.IsNullOrEmpty(value))
            {
                return fallback;
            }
            string normalized = value.Trim().ToLowerInvariant();
            if (normalized == "1" || normalized == "true" || normalized == "yes" || normalized == "on")
            {
                return true;
            }
            if (normalized == "0" || normalized == "false" || normalized == "no" || normalized == "off")
            {
                return false;
            }
            return fallback;
        }
    }
}
