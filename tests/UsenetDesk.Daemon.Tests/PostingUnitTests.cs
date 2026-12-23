using UsenetDesk.Core.Posting;
using UsenetDesk.Daemon.Posting;

namespace UsenetDesk.Daemon.Tests {
    public sealed class PostingUnitTests {
        private static readonly DateTimeOffset Now = new(2026, 12, 23, 9, 30, 0, TimeSpan.Zero);

        private static Identity Alice(string signature = "") {
            return new Identity { Label = "Home", DisplayName = "Alice Example", Email = "alice@example.invalid", Signature = signature };
        }

        private static Draft Reply() {
            return new Draft { Kind = DraftKind.Reply, Newsgroups = "test.group", Subject = "Re: Hello", References = "<root@x> <parent@x>", Body = "Thanks!", MessageId = "<mine@example.invalid>" };
        }

        [Fact]
        public void QuoteHasAnAttributionAndPrefixesEveryLine() {
            var quoted = ReplyQuoter.Quote("Bob <bob@example.com>", Now, "Line one\nLine two");

            Assert.StartsWith("On Wed, 23 Dec 2026 09:30 UTC, Bob <bob@example.com> wrote:\n> Line one\n> Line two", quoted, StringComparison.Ordinal);
            Assert.EndsWith("\n\n", quoted, StringComparison.Ordinal);
        }

        [Fact]
        public void QuoteDeepensExistingQuotesAndDropsTheOriginalSignature() {
            var quoted = ReplyQuoter.Quote("Bob", Now, "> earlier\nreply\n-- \nBob's signature");

            Assert.Contains(">> earlier", quoted, StringComparison.Ordinal);
            Assert.Contains("> reply", quoted, StringComparison.Ordinal);
            Assert.DoesNotContain("signature", quoted, StringComparison.Ordinal);
        }

        [Fact]
        public void LongQuotedLinesAreWrappedWithTheirPrefix() {
            var quoted = ReplyQuoter.Quote("Bob", Now, string.Join(' ', Enumerable.Repeat("word", 40)));

            foreach (var line in quoted.Split('\n').Skip(1).Where(line => line.Length > 0)) {
                Assert.True(line.Length <= ReplyQuoter.WrapColumn, line);
                Assert.StartsWith("> ", line, StringComparison.Ordinal);
            }
        }

        [Fact]
        public void ReplyReferencesEndWithTheParent() {
            Assert.Equal(["<root@x>", "<parent@x>", "<new@x>"], ReferencesBuilder.ForReply("<root@x> <parent@x>", "<new@x>"));
        }

        [Fact]
        public void VeryLongReferencesKeepTheFirstAndTheNewestEntries() {
            var many = string.Join(' ', Enumerable.Range(0, 80).Select(i => $"<message-number-{i:D4}@news.example.com>"));

            var references = ReferencesBuilder.ForReply(many, "<parent@x>");

            Assert.Equal("<message-number-0000@news.example.com>", references[0]);
            Assert.Equal("<parent@x>", references[^1]);
            Assert.True(string.Join(' ', references).Length <= 920);
        }

        [Theory]
        [InlineData("Hello", "Re: Hello")]
        [InlineData("Re: Hello", "Re: Hello")]
        [InlineData("RE: Hello", "RE: Hello")]
        public void ReplySubjectsDoNotStackPrefixes(string subject, string expected) {
            Assert.Equal(expected, ReferencesBuilder.ReplySubject(subject));
        }

        [Fact]
        public void MessageIdsAreUniqueAndUseTheConfiguredDomain() {
            var ids = Enumerable.Range(0, 200).Select(_ => MessageIdGenerator.Create("news.example.org")).ToHashSet();

            Assert.Equal(200, ids.Count);
            Assert.All(ids, id => Assert.EndsWith("@news.example.org>", id, StringComparison.Ordinal));
            Assert.EndsWith("@usenetdesk.invalid>", MessageIdGenerator.Create(null), StringComparison.Ordinal);
            Assert.True(UsenetDesk.Nntp.Parsing.MessageIdRules.IsValid(MessageIdGenerator.Create(null)));
        }

        [Fact]
        public void ComposedArticleHasTheRequiredHeaders() {
            var text = ArticleComposer.Compose(Reply(), Alice(), Now);

            Assert.Contains("From: Alice Example <alice@example.invalid>", text, StringComparison.Ordinal);
            Assert.Contains("Newsgroups: test.group\r\n", text, StringComparison.Ordinal);
            Assert.Contains("Message-ID: <mine@example.invalid>\r\n", text, StringComparison.Ordinal);
            Assert.Contains("References: <root@x> <parent@x>\r\n", text, StringComparison.Ordinal);
            Assert.Contains("Subject: Re: Hello\r\n", text, StringComparison.Ordinal);
            Assert.Contains("Date: Wed, 23 Dec 2026 09:30:00 +0000\r\n", text, StringComparison.Ordinal);
            Assert.Contains("User-Agent: UsenetDesk/", text, StringComparison.Ordinal);
            Assert.Contains("Content-Type: text/plain; charset=utf-8", text, StringComparison.Ordinal);
        }

        [Fact]
        public void ComposedArticleNeverRevealsTheMachine() {
            var text = ArticleComposer.Compose(Reply(), Alice(), Now);

            Assert.DoesNotContain(Environment.MachineName, text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Received:", text, StringComparison.Ordinal);
            Assert.DoesNotContain("NNTP-Posting-Host", text, StringComparison.Ordinal);
            Assert.DoesNotContain("X-Mailer", text, StringComparison.Ordinal);
        }

        [Fact]
        public void SignatureUsesTheStandardSeparator() {
            var text = ArticleComposer.Compose(Reply(), Alice("Alice\nhttps://example.invalid"), Now);

            Assert.Contains("Thanks!\r\n\r\n-- \r\nAlice\r\nhttps://example.invalid\r\n", text, StringComparison.Ordinal);
        }

        [Fact]
        public void NonAsciiSubjectsAndNamesAreEncodedInHeadersAndBodyStaysUtf8() {
            var draft = Reply();
            draft.Subject = "Re: Café ☕";
            draft.Body = "Grüße — 你好";
            var identity = Alice();
            identity.DisplayName = "Zoë Müller";

            var text = ArticleComposer.Compose(draft, identity, Now);

            var headers = text[..text.IndexOf("\r\n\r\n", StringComparison.Ordinal)];
            Assert.All(headers, character => Assert.True(character < 128, "headers must be ASCII"));
            Assert.Contains("=?utf-8?", headers, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Grüße — 你好", text, StringComparison.Ordinal);
        }

        [Fact]
        public void GroupListsAreCleanedAndDeduplicated() {
            Assert.Equal(["a.b", "c.d"], ArticleComposer.SplitGroups(" a.b, c.d ,A.B"));
        }
    }
}
