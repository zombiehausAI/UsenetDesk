using System.Text;
using UsenetDesk.Core.Theming;

namespace UsenetDesk.UI.Theming {
    /// <summary>Turns a theme into CSS custom properties. Only values that passed ThemeLoader's colour check ever get here.</summary>
    public static class ThemeCss {
        public static string ForSingle(Theme theme) {
            return $":root {{\n{Variables(theme)}}}\n";
        }

        /// <summary>No theme chosen: follow the system's light or dark setting.</summary>
        public static string ForSystem(Theme dark, Theme light) {
            return $":root {{\n{Variables(dark)}}}\n@media (prefers-color-scheme: light) {{\n:root {{\n{Variables(light)}}}\n}}\n";
        }

        private static string Variables(Theme theme) {
            var c = theme.Colors;
            var css = new StringBuilder();
            void Add(string name, string value) {
                css.Append("  --c-").Append(name).Append(": ").Append(value).Append(";\n");
            }

            Add("background", c.Background);
            Add("surface", c.Surface);
            Add("surface-alt", c.SurfaceAlt);
            Add("text", c.Text);
            Add("text-muted", c.TextMuted);
            Add("accent", c.Accent);
            Add("accent-text", c.AccentText);
            Add("border", c.Border);
            Add("success", c.Success);
            Add("warning", c.Warning);
            Add("danger", c.Danger);
            Add("selection", c.Selection);
            Add("selection-text", c.SelectionText);
            Add("link", c.Link);
            Add("scrim", theme.Mode == "light" ? "rgb(20 24 32 / 0.45)" : "rgb(0 0 0 / 0.55)");
            css.Append("  color-scheme: ").Append(theme.Mode == "light" ? "light" : "dark").Append(";\n");
            return css.ToString();
        }
    }
}
