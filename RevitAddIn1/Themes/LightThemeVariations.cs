using System;
using System.Collections.Generic;
using WpfColor = System.Windows.Media.Color;
using WpfColors = System.Windows.Media.Colors;

namespace RevitAddin1.Themes
{
    public static class LightThemeVariations
    {
        /// <summary>
        /// Option 1: Classic Gray Gradient (Dark to Light)
        /// Similar to dark theme but with gray tones
        /// </summary>
        public static Dictionary<string, WpfColor> GetClassicGrayGradient()
        {
            return new Dictionary<string, WpfColor>
            {
                ["ThemePrimaryDarkColor"] = WpfColor.FromRgb(0x70, 0x70, 0x70), // Darker gray for contrast
                ["ThemeSecondaryColor"] = WpfColor.FromRgb(0x90, 0x90, 0x90), // Medium gray
                ["ThemeWindowGradient1"] = WpfColor.FromRgb(0xF0, 0xF0, 0xF0), // Start lighter (top)
                ["ThemeWindowGradient2"] = WpfColor.FromRgb(0xC0, 0xC0, 0xC0), // Middle
                ["ThemeWindowGradient3"] = WpfColor.FromRgb(0x85, 0x85, 0x85), // End darker (bottom)
                ["ThemeTextColor"] = WpfColors.Black,
                ["ThemeContentBackground"] = WpfColors.White,
                ["ThemeContentText"] = WpfColors.Black,
                ["TabHoverColor"] = WpfColor.FromRgb(0xB0, 0xB0, 0xB0), // Light gray hover
                ["ButtonHoverColor"] = WpfColor.FromRgb(0xA0, 0xA0, 0xA0) // Slightly darker gray for buttons
            };
        }

        /// <summary>
        /// Option 2: Blue-Gray Gradient (Professional Look)
        /// Cool tones, sophisticated appearance
        /// </summary>
        public static Dictionary<string, WpfColor> GetBlueGrayGradient()
        {
            return new Dictionary<string, WpfColor>
            {
                ["ThemePrimaryDarkColor"] = WpfColor.FromRgb(0x60, 0x70, 0x80), // Blue-gray dark
                ["ThemeSecondaryColor"] = WpfColor.FromRgb(0x80, 0x90, 0xA0), // Blue-gray medium
                ["ThemeWindowGradient1"] = WpfColor.FromRgb(0xE8, 0xF0, 0xF8), // Start with very light blue (top)
                ["ThemeWindowGradient2"] = WpfColor.FromRgb(0xB0, 0xC0, 0xD0), // Middle blue-gray
                ["ThemeWindowGradient3"] = WpfColor.FromRgb(0x70, 0x80, 0x90), // End with blue-gray (bottom)
                ["ThemeTextColor"] = WpfColor.FromRgb(0x20, 0x20, 0x30), // Dark blue-black
                ["ThemeContentBackground"] = WpfColors.White,
                ["ThemeContentText"] = WpfColors.Black,
                ["TabHoverColor"] = WpfColor.FromRgb(0x87, 0xCE, 0xFA), // Sky blue hover
                ["ButtonHoverColor"] = WpfColor.FromRgb(0x70, 0xB8, 0xE8) // Professional blue for buttons
            };
        }

        /// <summary>
        /// Option 3: Warm Gray Gradient (Cozy Feel)
        /// Slightly warm-toned grays
        /// </summary>
        public static Dictionary<string, WpfColor> GetWarmGrayGradient()
        {
            return new Dictionary<string, WpfColor>
            {
                ["ThemePrimaryDarkColor"] = WpfColor.FromRgb(0x78, 0x70, 0x68), // Warm dark gray
                ["ThemeSecondaryColor"] = WpfColor.FromRgb(0x98, 0x90, 0x88), // Warm medium gray
                ["ThemeWindowGradient1"] = WpfColor.FromRgb(0xF8, 0xF5, 0xF2), // Start warm light (top)
                ["ThemeWindowGradient2"] = WpfColor.FromRgb(0xC8, 0xC0, 0xB8), // Middle warm
                ["ThemeWindowGradient3"] = WpfColor.FromRgb(0x88, 0x80, 0x78), // End warm dark (bottom)
                ["ThemeTextColor"] = WpfColor.FromRgb(0x30, 0x28, 0x20), // Warm dark text
                ["ThemeContentBackground"] = WpfColor.FromRgb(0xFF, 0xFE, 0xFD), // Slightly warm white
                ["ThemeContentText"] = WpfColors.Black,
                ["TabHoverColor"] = WpfColor.FromRgb(0xF4, 0xA4, 0x60), // Warm orange hover
                ["ButtonHoverColor"] = WpfColor.FromRgb(0xE8, 0x94, 0x50) // Slightly deeper warm orange for buttons
            };
        }

        /// <summary>
        /// Option 4: Steel Gradient (Industrial Look)
        /// Inspired by steel and metal tones
        /// </summary>
        public static Dictionary<string, WpfColor> GetSteelGradient()
        {
            return new Dictionary<string, WpfColor>
            {
                ["ThemePrimaryDarkColor"] = WpfColor.FromRgb(0x68, 0x78, 0x80), // Steel dark
                ["ThemeSecondaryColor"] = WpfColor.FromRgb(0x88, 0x98, 0xA0), // Steel medium
                ["ThemeWindowGradient1"] = WpfColor.FromRgb(0xF0, 0xF5, 0xF7), // Start light steel (top)
                ["ThemeWindowGradient2"] = WpfColor.FromRgb(0xB5, 0xC5, 0xCD), // Middle steel
                ["ThemeWindowGradient3"] = WpfColor.FromRgb(0x75, 0x85, 0x8D), // End steel (bottom)
                ["ThemeTextColor"] = WpfColor.FromRgb(0x20, 0x30, 0x38), // Steel dark text
                ["ThemeContentBackground"] = WpfColors.White,
                ["ThemeContentText"] = WpfColors.Black,
                ["TabHoverColor"] = WpfColor.FromRgb(0x70, 0x90, 0xB0), // Steel blue hover
                ["ButtonHoverColor"] = WpfColor.FromRgb(0x60, 0x80, 0xA0) // Industrial steel blue for buttons
            };
        }
    }

    /// <summary>
    /// Enhanced ViewModel that supports multiple light theme variations
    /// </summary>
    public enum LightThemeStyle
    {
        ClassicGray,
        BlueGray,
        WarmGray,
        Steel
    }
}