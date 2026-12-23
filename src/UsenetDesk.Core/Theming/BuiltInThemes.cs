namespace UsenetDesk.Core.Theming {
    public static class BuiltInThemes {
        public const string DarkName = "UsenetDesk Dark";
        public const string LightName = "UsenetDesk Light";

        public static Theme Dark { get; } = new() {
            Name = DarkName,
            Mode = "dark",
            Colors = new ThemeColors {
                Background = "#14161A",
                Surface = "#1B1E24",
                SurfaceAlt = "#232730",
                Text = "#E6E8EC",
                TextMuted = "#9AA1AD",
                Accent = "#5B9DFF",
                AccentText = "#0B1220",
                Border = "#343A46",
                Success = "#4CC38A",
                Warning = "#E5B14A",
                Danger = "#F0616D",
                Selection = "#2C4A7A",
                SelectionText = "#FFFFFF",
                Link = "#7DB4FF",
            },
        };

        public static Theme Light { get; } = new() {
            Name = LightName,
            Mode = "light",
            Colors = new ThemeColors {
                Background = "#F7F8FA",
                Surface = "#FFFFFF",
                SurfaceAlt = "#EEF0F4",
                Text = "#1B1E24",
                TextMuted = "#5C6470",
                Accent = "#1F6FEB",
                AccentText = "#FFFFFF",
                Border = "#CDD2DB",
                Success = "#1A7F4B",
                Warning = "#9A6700",
                Danger = "#C62F3C",
                Selection = "#CFE0FF",
                SelectionText = "#0B1B3A",
                Link = "#0B57D0",
            },
        };

        public static Theme For(string mode) {
            return string.Equals(mode, "light", StringComparison.OrdinalIgnoreCase) ? Light : Dark;
        }
    }
}
