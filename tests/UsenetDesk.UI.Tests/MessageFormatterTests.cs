using UsenetDesk.UI.State;

namespace UsenetDesk.UI.Tests {
    public sealed class MessageFormatterTests {
        [Fact]
        public void HtmlInAMessageStaysPlainText() {
            var lines = MessageFormatter.Format("<script>alert(1)</script>");

            var piece = Assert.Single(Assert.Single(lines).Pieces);
            Assert.Equal("<script>alert(1)</script>", piece.Text);
            Assert.Null(piece.Url);
        }

        [Fact]
        public void WebLinksAreFoundAndSentencePunctuationIsLeftOut() {
            var line = Assert.Single(MessageFormatter.Format("See https://example.org/a?b=1, then go."));

            Assert.Equal(["See ", "https://example.org/a?b=1", ", then go."], line.Pieces.Select(p => p.Text));
            Assert.Equal("https://example.org/a?b=1", line.Pieces[1].Url);
        }

        [Fact]
        public void OtherSchemesAreNotLinks() {
            var line = Assert.Single(MessageFormatter.Format("javascript:alert(1) file:///etc/passwd"));

            Assert.All(line.Pieces, p => Assert.Null(p.Url));
        }

        [Fact]
        public void QuotedLinesAreMarked() {
            var lines = MessageFormatter.Format("> old\nnew");

            Assert.True(lines[0].IsQuote);
            Assert.False(lines[1].IsQuote);
        }

        [Fact]
        public void TerminalControlSequencesAreRemoved() {
            var line = Assert.Single(MessageFormatter.Format("hi\u001b[31m red\u001b[0m"));

            Assert.DoesNotContain(line.Pieces, p => p.Text.Contains('\u001b', StringComparison.Ordinal));
        }
    }
}
