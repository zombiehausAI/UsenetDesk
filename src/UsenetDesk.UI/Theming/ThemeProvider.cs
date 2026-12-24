using UsenetDesk.Core.Paths;
using UsenetDesk.Core.Theming;

namespace UsenetDesk.UI.Theming {
    /// <summary>Chooses the window's theme: the user's own file if there is one, otherwise the built-in pair that follows the system.</summary>
    public sealed class ThemeProvider {
        public const string FileName = "window.json";

        public ThemeProvider(UserFolder folder) {
            var path = Path.Combine(folder.ThemesDirectory, FileName);
            if (File.Exists(path)) {
                var loaded = ThemeLoader.LoadFile(path);
                Css = ThemeCss.ForSingle(loaded.Theme);
                Problems = loaded.Problems;
            } else {
                Css = ThemeCss.ForSystem(BuiltInThemes.Dark, BuiltInThemes.Light);
                Problems = [];
            }
        }

        public string Css { get; }

        /// <summary>Why the chosen theme fell back to defaults, in plain words. Empty when all is well.</summary>
        public IReadOnlyList<string> Problems { get; }
    }
}
