using UsenetDesk.Core.Theming;

namespace UsenetDesk.Core.Tests {
    public sealed class ThemeLoaderTests {
        [Fact]
        public void BuiltInThemesAreComplete() {
            foreach (var theme in new[] { BuiltInThemes.Dark, BuiltInThemes.Light }) {
                foreach (var property in typeof(ThemeColors).GetProperties()) {
                    Assert.True(ThemeLoader.IsValidColor((string?)property.GetValue(theme.Colors)), $"{theme.Name}.{property.Name}");
                }
            }
        }

        [Fact]
        public void ThemesRoundTripThroughJson() {
            var json = ThemeLoader.Serialize(BuiltInThemes.Light);

            var result = ThemeLoader.Parse(json);

            Assert.Empty(result.Problems);
            Assert.Equal(BuiltInThemes.Light.Colors.Accent, result.Theme.Colors.Accent);
            Assert.Equal(BuiltInThemes.LightName, result.Theme.Name);
        }

        [Fact]
        public void IncompleteThemesAreFilledFromTheBuiltInOneAndSayWhy() {
            var result = ThemeLoader.Parse("{\"name\":\"Mine\",\"mode\":\"light\",\"colors\":{\"accent\":\"#ff0000\"}}", label: "mine.json");

            Assert.Equal("#FF0000", result.Theme.Colors.Accent);
            Assert.Equal(BuiltInThemes.Light.Colors.Background, result.Theme.Colors.Background);
            Assert.Contains(result.Problems, problem => problem.Contains("\"Background\" is missing", StringComparison.Ordinal));
        }

        [Fact]
        public void BadColorsAreReplacedAndReported() {
            var json = ThemeLoader.Serialize(BuiltInThemes.Dark).Replace("#5B9DFF", "blue", StringComparison.Ordinal);

            var result = ThemeLoader.Parse(json, label: "x.json");

            Assert.Equal(BuiltInThemes.Dark.Colors.Accent, result.Theme.Colors.Accent);
            Assert.Contains(result.Problems, problem => problem.Contains("\"blue\"", StringComparison.Ordinal));
        }

        [Theory]
        [InlineData("not json at all")]
        [InlineData("")]
        [InlineData("null")]
        public void BrokenFilesFallBackToTheBuiltInTheme(string json) {
            var result = ThemeLoader.Parse(json, "light");

            Assert.Equal(BuiltInThemes.LightName, result.Theme.Name);
            Assert.Single(result.Problems);
        }

        [Fact]
        public void MissingFilesFallBackWithAReason() {
            var result = ThemeLoader.LoadFile("/nonexistent/theme.json");

            Assert.Equal(BuiltInThemes.DarkName, result.Theme.Name);
            Assert.Contains("could not be read", result.Problems[0], StringComparison.Ordinal);
        }

        [Fact]
        public void UnknownPropertiesAndCommentsAreTolerated() {
            var json = "{ // my theme\n \"name\": \"X\", \"futureThing\": 5, \"colors\": {} }";

            var result = ThemeLoader.Parse(json);

            Assert.Equal("X", result.Theme.Name);
        }
    }
}
