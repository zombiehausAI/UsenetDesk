using UsenetDesk.Core.Groups;
using UsenetDesk.Core.Servers;
using UsenetDesk.Nntp.Parsing;

namespace UsenetDesk.Nntp.Tests {
    public sealed class ParserTests {
        private static string Fixture(string name) {
            return File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
        }

        [Fact]
        public void OverviewFixtureParsesGoodLinesAndSkipsBadOnes() {
            var (headers, skipped) = OverviewParser.ParseBlock(Fixture("overview.txt"));

            Assert.Equal([1L, 2L, 3L], headers.Select(header => header.Number));
            Assert.Equal(3, skipped);
        }

        [Fact]
        public void OverviewFieldsAreParsed() {
            var (headers, _) = OverviewParser.ParseBlock(Fixture("overview.txt"));

            var first = headers[0];
            Assert.Equal("<one@example.com>", first.MessageId);
            Assert.Equal("Hello world", first.Subject);
            Assert.Equal(new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero), first.Date);
            Assert.Equal(1200, first.Bytes);
            Assert.Equal(20, first.Lines);
            Assert.Equal("<one@example.com> <two@example.com>", headers[2].References);
        }

        [Fact]
        public void EncodedWordsInSubjectsAreDecoded() {
            var (headers, _) = OverviewParser.ParseBlock(Fixture("overview.txt"));

            Assert.Equal("Äpfel und Bäume", headers[1].Subject);
        }

        [Fact]
        public void DatesWithZonesAndCommentsAreNormalizedToUtc() {
            var (headers, _) = OverviewParser.ParseBlock(Fixture("overview.txt"));

            Assert.Equal(new DateTimeOffset(2026, 12, 22, 11, 30, 0, TimeSpan.Zero), headers[1].Date);
            Assert.Equal(new DateTimeOffset(2026, 12, 23, 13, 15, 0, TimeSpan.Zero), headers[2].Date);
            Assert.Equal(TimeSpan.Zero, headers[2].Date.Offset);
        }

        [Theory]
        [InlineData("Tue, 22 Dec 2026 10:00:00 EST", 15)]
        [InlineData("22 Dec 2026 10:00:00 PST", 18)]
        [InlineData("Tue, 22 Dec 2026 10:00:00 UT", 10)]
        public void NamedZonesAreUnderstood(string text, int expectedUtcHour) {
            Assert.True(DateHeaderParser.TryParse(text, out var date));
            Assert.Equal(expectedUtcHour, date.UtcDateTime.Hour);
        }

        [Theory]
        [InlineData("")]
        [InlineData("not a date")]
        [InlineData(null)]
        public void GarbageDatesAreRejected(string? text) {
            Assert.False(DateHeaderParser.TryParse(text, out _));
        }

        [Theory]
        [InlineData("<a@b>", true)]
        [InlineData("<abc.def$ghi@news.example.com>", true)]
        [InlineData("a@b", false)]
        [InlineData("<a b@c>", false)]
        [InlineData("<>", false)]
        [InlineData("<a<b@c>", false)]
        [InlineData("", false)]
        public void MessageIdRulesAreEnforced(string value, bool valid) {
            Assert.Equal(valid, MessageIdRules.IsValid(value));
        }

        [Fact]
        public void ListActiveReadsStatusFlags() {
            var groups = ListActiveParser.ParseBlock(Fixture("list-active.txt"));

            Assert.Equal(["alt.test.one", "alt.test.two", "alt.moderated", "alt.odd"], groups.Select(group => group.Name));
            Assert.Equal(new GroupInfo("alt.test.one", 100, 150, PostingStatus.Allowed), groups[0]);
            Assert.Equal(PostingStatus.NotAllowed, groups[1].Status);
            Assert.Equal(PostingStatus.Moderated, groups[2].Status);
            Assert.Equal(PostingStatus.Unknown, groups[3].Status);
        }

        [Theory]
        [InlineData(200, true, true, PostingCapability.Allowed)]
        [InlineData(200, true, false, PostingCapability.Prohibited)]
        [InlineData(201, true, true, PostingCapability.Prohibited)]
        public void PostingIsDecidedByGreetingAndCapabilities(int greeting, bool known, bool post, PostingCapability expected) {
            var caps = new ServerCapabilities(greeting, "hi", known, post, true, []);

            Assert.Equal(expected, caps.Posting);
        }

        [Fact]
        public void WithoutCapabilitiesTheGreetingDecides() {
            Assert.Equal(PostingCapability.Allowed, CapabilitiesParser.Unavailable(200, "hi").Posting);
            Assert.Equal(PostingCapability.Prohibited, CapabilitiesParser.Unavailable(201, "hi").Posting);
            Assert.Equal(PostingCapability.Unknown, CapabilitiesParser.Unavailable(0, "?").Posting);
        }

        [Fact]
        public void CapabilityListIsReadCaseInsensitively() {
            var caps = CapabilitiesParser.Parse(200, "ok", "VERSION 2\r\nover MSGID\r\nPOST\r\n");

            Assert.True(caps.AdvertisesPost);
            Assert.True(caps.AdvertisesOver);
            Assert.Equal(3, caps.Raw.Count);
        }
    }
}
