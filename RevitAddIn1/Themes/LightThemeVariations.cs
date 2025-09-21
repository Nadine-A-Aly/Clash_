using System;
using System.Collections.Generic;
using System.Windows.Media;
using WpfColor = System.Windows.Media.Color;
using WpfColors = System.Windows.Media.Colors;

namespace RevitAddIn1.Themes
{
    public static class LightThemeVariations
    {
        /// <summary>
        /// Option 1: Classic Gray Gradient - FIXED to make content areas gray
        /// </summary>
        public static Dictionary<string, object> GetClassicGrayGradient()
        {
            return new Dictionary<string, object>
            {
                ["ThemePrimaryDarkColor"] = WpfColor.FromRgb(0x70, 0x70, 0x70),
                ["ThemeSecondaryColor"] = WpfColor.FromRgb(0x90, 0x90, 0x90),
                ["ThemeWindowGradient1"] = WpfColor.FromRgb(0xF0, 0xF0, 0xF0),
                ["ThemeWindowGradient2"] = WpfColor.FromRgb(0xC0, 0xC0, 0xC0),
                ["ThemeWindowGradient3"] = WpfColor.FromRgb(0x85, 0x85, 0x85),
                ["ThemeTextColor"] = WpfColors.Black,

                // FIXED: Content areas are now gray instead of white
                ["ThemeContentBackground"] = WpfColor.FromRgb(0xE8, 0xE8, 0xE8), // Light gray
                ["ThemeContentText"] = WpfColor.FromRgb(0x2C, 0x2C, 0x2C),
                ["ThemeControlBackground"] = WpfColor.FromRgb(0xF5, 0xF5, 0xF5), // Very light gray
                ["ThemeControlText"] = WpfColor.FromRgb(0x2C, 0x2C, 0x2C),
                ["ThemeControlBorder"] = WpfColor.FromRgb(0xBD, 0xC3, 0xC7),

                // Interactive colors
                ["ThemeHoverColor"] = WpfColor.FromRgb(0xB0, 0xB0, 0xB0),
                ["ThemeActiveColor"] = WpfColor.FromRgb(0xA0, 0xA0, 0xA0),
                ["ThemeAccentColor"] = WpfColor.FromRgb(0x21, 0x96, 0xF3),

                ["TabHoverColor"] = new SolidColorBrush(WpfColor.FromRgb(0xB0, 0xB0, 0xB0)),
                ["ButtonHoverColor"] = new SolidColorBrush(WpfColor.FromRgb(0xA0, 0xA0, 0xA0))
            };
        }

        /// <summary>
        /// Option 2: Blue-Gray Gradient - FIXED to make content areas blue-gray
        /// </summary>
        public static Dictionary<string, object> GetBlueGrayGradient()
        {
            return new Dictionary<string, object>
            {
                ["ThemePrimaryDarkColor"] = WpfColor.FromRgb(0x60, 0x70, 0x80),
                ["ThemeSecondaryColor"] = WpfColor.FromRgb(0x80, 0x90, 0xA0),
                ["ThemeWindowGradient1"] = WpfColor.FromRgb(0xE8, 0xF0, 0xF8),
                ["ThemeWindowGradient2"] = WpfColor.FromRgb(0xB0, 0xC0, 0xD0),
                ["ThemeWindowGradient3"] = WpfColor.FromRgb(0x70, 0x80, 0x90),
                ["ThemeTextColor"] = WpfColor.FromRgb(0x20, 0x20, 0x30),

                // FIXED: Blue-gray content areas
                ["ThemeContentBackground"] = WpfColor.FromRgb(0xD0, 0xE0, 0xF0), // Light blue-gray
                ["ThemeContentText"] = WpfColor.FromRgb(0x1A, 0x2B, 0x3D),
                ["ThemeControlBackground"] = WpfColor.FromRgb(0xE8, 0xF0, 0xF8),
                ["ThemeControlText"] = WpfColor.FromRgb(0x1A, 0x2B, 0x3D),
                ["ThemeControlBorder"] = WpfColor.FromRgb(0x87, 0x96, 0xAB),

                // Interactive colors
                ["ThemeHoverColor"] = WpfColor.FromRgb(0x87, 0xCE, 0xFA),
                ["ThemeActiveColor"] = WpfColor.FromRgb(0x70, 0xB8, 0xE8),
                ["ThemeAccentColor"] = WpfColor.FromRgb(0x21, 0x96, 0xF3),

                ["TabHoverColor"] = new SolidColorBrush(WpfColor.FromRgb(0x87, 0xCE, 0xFA)),
                ["ButtonHoverColor"] = new SolidColorBrush(WpfColor.FromRgb(0x70, 0xB8, 0xE8))
            };
        }

        /// <summary>
        /// Option 3: Warm Gray Gradient - FIXED to make content areas warm-toned
        /// </summary>
        public static Dictionary<string, object> GetWarmGrayGradient()
        {
            return new Dictionary<string, object>
            {
                ["ThemePrimaryDarkColor"] = WpfColor.FromRgb(0x78, 0x70, 0x68),
                ["ThemeSecondaryColor"] = WpfColor.FromRgb(0x98, 0x90, 0x88),
                ["ThemeWindowGradient1"] = WpfColor.FromRgb(0xF8, 0xF5, 0xF2),
                ["ThemeWindowGradient2"] = WpfColor.FromRgb(0xC8, 0xC0, 0xB8),
                ["ThemeWindowGradient3"] = WpfColor.FromRgb(0x88, 0x80, 0x78),
                ["ThemeTextColor"] = WpfColor.FromRgb(0x30, 0x28, 0x20),

                // FIXED: Warm-toned content areas
                ["ThemeContentBackground"] = WpfColor.FromRgb(0xF0, 0xE8, 0xE0), // Warm beige
                ["ThemeContentText"] = WpfColor.FromRgb(0x3C, 0x2E, 0x20),
                ["ThemeControlBackground"] = WpfColor.FromRgb(0xF8, 0xF5, 0xF2),
                ["ThemeControlText"] = WpfColor.FromRgb(0x3C, 0x2E, 0x20),
                ["ThemeControlBorder"] = WpfColor.FromRgb(0xD4, 0xC4, 0xB4),

                // Interactive colors
                ["ThemeHoverColor"] = WpfColor.FromRgb(0xF4, 0xA4, 0x60),
                ["ThemeActiveColor"] = WpfColor.FromRgb(0xE8, 0x94, 0x50),
                ["ThemeAccentColor"] = WpfColor.FromRgb(0xF4, 0xA4, 0x60),

                ["TabHoverColor"] = new SolidColorBrush(WpfColor.FromRgb(0xF4, 0xA4, 0x60)),
                ["ButtonHoverColor"] = new SolidColorBrush(WpfColor.FromRgb(0xE8, 0x94, 0x50))
            };
        }

        /// <summary>
        /// Option 4: Steel Gradient - FIXED to make content areas steel-blue
        /// </summary>
        public static Dictionary<string, object> GetSteelGradient()
        {
            return new Dictionary<string, object>
            {
                ["ThemePrimaryDarkColor"] = WpfColor.FromRgb(0x68, 0x78, 0x80),
                ["ThemeSecondaryColor"] = WpfColor.FromRgb(0x88, 0x98, 0xA0),
                ["ThemeWindowGradient1"] = WpfColor.FromRgb(0xF0, 0xF5, 0xF7),
                ["ThemeWindowGradient2"] = WpfColor.FromRgb(0xB5, 0xC5, 0xCD),
                ["ThemeWindowGradient3"] = WpfColor.FromRgb(0x75, 0x85, 0x8D),
                ["ThemeTextColor"] = WpfColor.FromRgb(0x20, 0x30, 0x38),

                // FIXED: Steel-blue content areas
                ["ThemeContentBackground"] = WpfColor.FromRgb(0xE0, 0xE8, 0xF0), // Light steel blue
                ["ThemeContentText"] = WpfColor.FromRgb(0x1E, 0x2A, 0x35),
                ["ThemeControlBackground"] = WpfColor.FromRgb(0xF0, 0xF5, 0xF7),
                ["ThemeControlText"] = WpfColor.FromRgb(0x1E, 0x2A, 0x35),
                ["ThemeControlBorder"] = WpfColor.FromRgb(0x9A, 0xAA, 0xBA),

                // Interactive colors
                ["ThemeHoverColor"] = WpfColor.FromRgb(0x70, 0x90, 0xB0),
                ["ThemeActiveColor"] = WpfColor.FromRgb(0x60, 0x80, 0xA0),
                ["ThemeAccentColor"] = WpfColor.FromRgb(0x70, 0x90, 0xB0),

                ["TabHoverColor"] = new SolidColorBrush(WpfColor.FromRgb(0x70, 0x90, 0xB0)),
                ["ButtonHoverColor"] = new SolidColorBrush(WpfColor.FromRgb(0x60, 0x80, 0xA0))
            };
        }
    }

    public enum LightThemeStyle
    {
        ClassicGray,
        BlueGray,
        WarmGray,
        Steel
    }
}