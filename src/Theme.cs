using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace TimeZoneConverter
{
    /// <summary>Windows 11 Fluent color palettes. Swapping them updates every DynamicResource live.</summary>
    public static class Theme
    {
        static readonly Dictionary<string, string> Dark = new Dictionary<string, string>
        {
            { "WindowBg", "#202020" }, { "CardBg", "#2B2B2B" }, { "CardStroke", "#1E1E1E" },
            { "ControlFill", "#2D2D2D" }, { "ControlFillHover", "#353535" }, { "ControlFillPressed", "#272727" },
            { "ControlStroke", "#3E3E3E" }, { "InputFocused", "#1F1F1F" },
            { "FlyoutBg", "#2C2C2C" }, { "ItemHover", "#383838" }, { "ItemSelected", "#3B3B3B" },
            { "TextPrimary", "#FFFFFF" }, { "TextSecondary", "#C5C5C5" }, { "TextTertiary", "#8F8F8F" },
            { "Accent", "#60CDFF" }, { "AccentHover", "#5AB9E6" }, { "AccentText", "#000000" },
            { "CautionBg", "#433519" }, { "CautionStroke", "#4F4120" }, { "CautionIcon", "#FCE100" },
            { "Success", "#6CCB5F" }, { "Divider", "#3A3A3A" }, { "ScrollThumb", "#9A9A9A" },
            { "Sun", "#FFC83D" }, { "Moon", "#A9A6F5" },
        };

        static readonly Dictionary<string, string> Light = new Dictionary<string, string>
        {
            { "WindowBg", "#F3F3F3" }, { "CardBg", "#FBFBFB" }, { "CardStroke", "#E5E5E5" },
            { "ControlFill", "#FFFFFF" }, { "ControlFillHover", "#F6F6F6" }, { "ControlFillPressed", "#F0F0F0" },
            { "ControlStroke", "#D4D4D4" }, { "InputFocused", "#FFFFFF" },
            { "FlyoutBg", "#FAFAFA" }, { "ItemHover", "#ECECEC" }, { "ItemSelected", "#E6E6E6" },
            { "TextPrimary", "#1B1B1B" }, { "TextSecondary", "#5C5C5C" }, { "TextTertiary", "#8A8A8A" },
            { "Accent", "#005FB8" }, { "AccentHover", "#196EBF" }, { "AccentText", "#FFFFFF" },
            { "CautionBg", "#FFF4CE" }, { "CautionStroke", "#F0E0A8" }, { "CautionIcon", "#9D5D00" },
            { "Success", "#0F7B0F" }, { "Divider", "#E5E5E5" }, { "ScrollThumb", "#8A8A8A" },
            { "Sun", "#D18700" }, { "Moon", "#5B57C9" },
        };

        public static void Apply(ResourceDictionary res, bool dark)
        {
            foreach (var kv in dark ? Dark : Light)
            {
                var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(kv.Value));
                b.Freeze();
                res[kv.Key] = b;
            }
        }

        public static Color Get(bool dark, string key)
        {
            return (Color)ColorConverter.ConvertFromString((dark ? Dark : Light)[key]);
        }

        // ---- title bar colors (Windows 10 20H1+ / Windows 11) ----

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;
        const int DWMWA_CAPTION_COLOR = 35;
        const int DWMWA_TEXT_COLOR = 36;

        public static void ApplyTitleBar(Window w, bool dark)
        {
            try
            {
                var hwnd = new WindowInteropHelper(w).Handle;
                if (hwnd == IntPtr.Zero) return;
                int on = dark ? 1 : 0;
                if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref on, 4) != 0)
                    DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref on, 4);
                // Windows 11: paint the caption the same color as the window so it looks seamless.
                int caption = ToColorRef(Get(dark, "WindowBg"));
                int text = ToColorRef(Get(dark, "TextPrimary"));
                DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref caption, 4);
                DwmSetWindowAttribute(hwnd, DWMWA_TEXT_COLOR, ref text, 4);
            }
            catch (Exception) { }
        }

        static int ToColorRef(Color c) { return c.R | (c.G << 8) | (c.B << 16); }
    }
}
