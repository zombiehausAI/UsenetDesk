using UsenetDesk.Core.Api;
using UsenetDesk.Tui.Compose;
using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.Tests {
    public class TerminalBasicsTests {
        [Fact]
        public void KeyParserReadsArrowsAndText() {
            var keys = KeyParser.Parse("a\u001b[A\u001b[6~é"u8);
            Assert.Equal([Key.Of('a'), Key.Special(KeyCode.Up), Key.Special(KeyCode.PageDown), new Key(KeyCode.Character, "é")], keys);
        }

        [Fact]
        public void KeyParserDropsUnknownSequencesAndKeepsLoneEscape() {
            Assert.Empty(KeyParser.Parse("\u001b[99;5X"u8));
            Assert.Equal([Key.Special(KeyCode.Escape)], KeyParser.Parse("\u001b"u8));
        }

        [Fact]
        public void KeyParserMarksControlKeys() {
            var key = Assert.Single(KeyParser.Parse([0x03]));
            Assert.True(key.Ctrl);
            Assert.Equal("c", key.Text);
        }

        [Fact]
        public void WideCharactersTakeTwoColumnsAndAreClipped() {
            var buffer = new ScreenBuffer(5, 1, default);
            var canvas = new Canvas(buffer, 0, 0, 5, 1);
            Assert.Equal(4, canvas.Text(0, 0, "日本", default));
            Assert.Equal(0, canvas.Text(4, 0, "日", default));
            Assert.Equal("日本", buffer.ToText().Trim());
        }

        [Fact]
        public void TruncateAddsEllipsisWithinWidth() {
            var cut = Canvas.Truncate("abcdefghij", 5);
            Assert.Equal("abcd…", cut);
        }

        [Fact]
        public void RendererSendsOnlyChangedCells() {
            var renderer = new AnsiRenderer(ColorMode.TrueColor);
            var buffer = new ScreenBuffer(10, 2, default);
            Assert.NotEmpty(renderer.Render(buffer));
            Assert.Empty(renderer.Render(buffer));
            new Canvas(buffer, 0, 0, 10, 2).Text(3, 1, "x", default);
            var diff = renderer.Render(buffer);
            Assert.Contains("\u001b[2;4H", diff, StringComparison.Ordinal);
            Assert.DoesNotContain("\u001b[1;1H", diff, StringComparison.Ordinal);
        }

        [Fact]
        public void NoColorModeEmitsNoColorCodes() {
            var renderer = new AnsiRenderer(ColorMode.None);
            var buffer = new ScreenBuffer(4, 1, new Style(new Rgb(1, 2, 3), new Rgb(4, 5, 6), Bold: true));
            var output = renderer.Render(buffer);
            Assert.DoesNotContain("38;", output, StringComparison.Ordinal);
            Assert.DoesNotContain("48;", output, StringComparison.Ordinal);
            Assert.Contains(";1", output, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData("1", null, ColorMode.None)]
        [InlineData(null, "truecolor", ColorMode.TrueColor)]
        [InlineData(null, null, ColorMode.Ansi256)]
        public void ColorModeFollowsEnvironment(string? noColor, string? colorTerm, ColorMode expected) {
            var mode = ColorModeDetector.Detect(name => name switch {
                "NO_COLOR" => noColor,
                "COLORTERM" => colorTerm,
                "TERM" => "xterm-256color",
                _ => null,
            });
            Assert.Equal(expected, mode);
        }

        [Fact]
        public void WrapperKeepsQuotePrefixAndBreaksLongWords() {
            var lines = TextWrapper.Wrap("> one two three four five six seven\n" + new string('x', 25), 12);
            Assert.All(lines.Take(lines.Count - 3), line => Assert.StartsWith(">", line, StringComparison.Ordinal));
            Assert.All(lines, line => Assert.True(CharWidth.Of(line) <= 12));
        }

        [Fact]
        public void DraftFileRoundTrips() {
            var draft = new DraftDto(Guid.NewGuid(), UsenetDesk.Core.Posting.DraftKind.NewPost, "a.b,c.d", "Hi there", string.Empty, "line1\n\nline3", null, null, "<x@y>", string.Empty, DateTimeOffset.UtcNow);
            var parts = DraftFile.Parse(DraftFile.Format(draft));
            Assert.Equal(new DraftParts("a.b,c.d", "Hi there", "line1\n\nline3"), parts);
        }

        [Fact]
        public void DraftFileAcceptsWindowsLineEndingsAndMissingBody() {
            var parts = DraftFile.Parse("Newsgroups: x.y\r\nSubject: S\r\n\r\nbody\r\n");
            Assert.Equal(new DraftParts("x.y", "S", "body"), parts);
            Assert.Equal(string.Empty, DraftFile.Parse("Subject: only").Body);
        }
    }
}
