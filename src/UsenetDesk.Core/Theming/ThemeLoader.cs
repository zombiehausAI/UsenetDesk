using System.Text.Json;
using System.Text.RegularExpressions;

namespace UsenetDesk.Core.Theming {
    /// <summary>Loads theme files. A bad or incomplete theme never breaks the app: the missing parts come from the built-in theme, and the problems are reported.</summary>
    public static partial class ThemeLoader {
        private static readonly JsonSerializerOptions Options = new() {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };

        private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        [GeneratedRegex(@"^#[0-9A-Fa-f]{6}$", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
        private static partial Regex HexColor();

        public static bool IsValidColor(string? value) {
            return value is not null && HexColor().IsMatch(value);
        }

        public static ThemeLoadResult LoadFile(string path, string fallbackMode = "dark") {
            try {
                return Parse(File.ReadAllText(path), fallbackMode, Path.GetFileName(path));
            } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
                return Fallback(fallbackMode, $"The theme file {Path.GetFileName(path)} could not be read ({ex.Message}). Using the built-in theme.");
            }
        }

        public static ThemeLoadResult Parse(string json, string fallbackMode = "dark", string label = "theme") {
            Theme? theme;
            try {
                theme = JsonSerializer.Deserialize<Theme>(json, Options);
            } catch (JsonException ex) {
                return Fallback(fallbackMode, $"{label} is not valid JSON ({ex.Message}). Using the built-in theme.");
            }

            if (theme is null) {
                return Fallback(fallbackMode, $"{label} is empty. Using the built-in theme.");
            }

            var problems = new List<string>();
            if (theme.SchemaVersion > Theme.CurrentSchemaVersion) {
                problems.Add($"{label} was made for a newer UsenetDesk; some parts may be ignored.");
            }

            var baseTheme = BuiltInThemes.For(string.IsNullOrWhiteSpace(theme.Mode) ? fallbackMode : theme.Mode);
            var merged = new Theme { Name = string.IsNullOrWhiteSpace(theme.Name) ? Path.GetFileNameWithoutExtension(label) : theme.Name, Mode = baseTheme.Mode, SchemaVersion = Theme.CurrentSchemaVersion };
            foreach (var property in typeof(ThemeColors).GetProperties()) {
                var supplied = (string?)property.GetValue(theme.Colors);
                var fallback = (string?)property.GetValue(baseTheme.Colors)!;
                if (string.IsNullOrEmpty(supplied)) {
                    problems.Add($"{label}: color \"{property.Name}\" is missing; using {fallback}.");
                    property.SetValue(merged.Colors, fallback);
                } else if (!IsValidColor(supplied)) {
                    problems.Add($"{label}: color \"{property.Name}\" is \"{supplied}\", which is not a #RRGGBB value; using {fallback}.");
                    property.SetValue(merged.Colors, fallback);
                } else {
                    property.SetValue(merged.Colors, supplied.ToUpperInvariant());
                }
            }

            return new ThemeLoadResult(merged, problems);
        }

        public static string Serialize(Theme theme) {
            return JsonSerializer.Serialize(theme, WriteOptions);
        }

        private static ThemeLoadResult Fallback(string mode, string problem) {
            return new ThemeLoadResult(BuiltInThemes.For(mode), [problem]);
        }
    }
}
