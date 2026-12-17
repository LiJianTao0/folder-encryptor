using System;
using System.Drawing;
using System.IO;
using Microsoft.Win32;

namespace FolderEncryptor
{
    /// <summary>全局主题（苹果设置风格：纯白/浅灰卡片，深色为黑底深灰卡片）</summary>
    public static class Theme
    {
        public static bool IsDark { get; private set; }
        public static event EventHandler Changed;

        public static Color Bg { get { return IsDark ? Color.FromArgb(0, 0, 0) : Color.FromArgb(242, 242, 247); } }
        public static Color Card { get { return IsDark ? Color.FromArgb(28, 28, 30) : Color.FromArgb(255, 255, 255); } }
        public static Color CardBorder { get { return IsDark ? Color.FromArgb(58, 58, 62) : Color.FromArgb(224, 224, 230); } }
        public static Color Label { get { return IsDark ? Color.FromArgb(255, 255, 255) : Color.FromArgb(28, 28, 30); } }
        public static Color Label2 { get { return IsDark ? Color.FromArgb(142, 142, 147) : Color.FromArgb(110, 110, 115); } }
        public static Color Sep { get { return IsDark ? Color.FromArgb(54, 54, 58) : Color.FromArgb(229, 229, 234); } }
        public static Color Track { get { return IsDark ? Color.FromArgb(44, 44, 46) : Color.FromArgb(233, 233, 238); } }
        public static Color SegSelected { get { return IsDark ? Color.FromArgb(99, 99, 102) : Color.FromArgb(255, 255, 255); } }
        public static Color Blue { get { return IsDark ? Color.FromArgb(10, 132, 255) : Color.FromArgb(0, 122, 255); } }
        public static Color BluePress { get { return IsDark ? Color.FromArgb(64, 156, 255) : Color.FromArgb(0, 98, 204); } }
        public static Color Green { get { return IsDark ? Color.FromArgb(48, 209, 88) : Color.FromArgb(52, 199, 89); } }
        public static Color Red { get { return IsDark ? Color.FromArgb(255, 69, 58) : Color.FromArgb(255, 59, 48); } }
        public static Color SwitchOff { get { return IsDark ? Color.FromArgb(57, 57, 61) : Color.FromArgb(233, 233, 235); } }
        public static Color ButtonSecondaryBg { get { return IsDark ? Color.FromArgb(44, 44, 46) : Color.FromArgb(229, 229, 234); } }
        public static Color WindowBorder { get { return IsDark ? Color.FromArgb(58, 58, 62) : Color.FromArgb(208, 208, 216); } }

        private static string ConfigPath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FolderEncryptor");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return Path.Combine(dir, "theme.txt");
            }
        }

        public static void Load()
        {
            IsDark = ReadSystemDark();
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string s = File.ReadAllText(ConfigPath).Trim().ToLower();
                    if (s == "dark") IsDark = true;
                    else if (s == "light") IsDark = false;
                }
            }
            catch { }
        }

        public static void SetDark(bool dark)
        {
            if (IsDark == dark) return;
            IsDark = dark;
            try { File.WriteAllText(ConfigPath, dark ? "dark" : "light"); }
            catch { }
            if (Changed != null) Changed(null, EventArgs.Empty);
        }

        private static bool ReadSystemDark()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object v = key.GetValue("AppsUseLightTheme");
                        if (v is int) return (int)v == 0;
                    }
                }
            }
            catch { }
            return false;
        }
    }
}
