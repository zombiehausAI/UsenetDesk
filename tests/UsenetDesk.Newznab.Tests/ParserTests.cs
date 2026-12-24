using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Newznab.Tests {
    public class ParserTests {
        private static readonly Guid IndexerId = Guid.NewGuid();

        [Fact]
        public void CapsListsSearchTypesAndCategories() {
            var caps = CapsParser.Parse(Fixture.Xml("caps.xml"));
            Assert.Equal("Example Indexer", caps.Title);
            Assert.True(caps.SupportsSearch);
            Assert.True(caps.SupportsTv);
            Assert.False(caps.SupportsMovie);
            Assert.Equal(50, caps.MaxResults);
            Assert.Contains(new IndexerCategory(2040, "Movies/HD", 2000), caps.Categories);
            Assert.Contains(new IndexerCategory(5000, "TV", null), caps.Categories);
        }

        [Fact]
        public void CapsRejectsPagesThatAreNotNewznab() {
            var ex = Assert.Throws<IndexerException>(() => CapsParser.Parse(System.Xml.Linq.XDocument.Parse("<html><body>Login</body></html>")));
            Assert.Contains("Newznab", ex.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void ErrorAnswersBecomeReadableMessages() {
            var ex = Assert.Throws<IndexerException>(() => ResultsParser.Parse(Fixture.Xml("error.xml"), IndexerId, "X"));
            Assert.Contains("API key", ex.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void SearchReadsAttributesAndFallsBackToEnclosureAndPubDate() {
            var results = ResultsParser.Parse(Fixture.Xml("search.xml"), IndexerId, "Example");
            Assert.Equal(3, results.Count);

            var first = results[0];
            Assert.Equal("abc123def456", first.ResultId);
            Assert.Equal(1_500_000_000, first.Size);
            Assert.Equal("alt.binaries.example", first.Group);
            Assert.Equal("poster@example.invalid (Poster)", first.Poster);
            Assert.Equal(42, first.Grabs);
            Assert.Equal(new DateTimeOffset(2026, 3, 3, 9, 30, 0, TimeSpan.Zero), first.PostedAt);
            Assert.Equal("Example", first.IndexerName);

            Assert.Equal("ffff0001", results[1].ResultId);
            Assert.Equal(1234, results[1].Size);
            Assert.Equal(new DateTimeOffset(2026, 3, 4, 10, 0, 0, TimeSpan.Zero), results[1].PostedAt);

            Assert.Equal(0, results[2].Size);
        }

        [Fact]
        public void ResultIdsNeverContainUrlsOrKeys() {
            var results = ResultsParser.Parse(Fixture.Xml("search.xml"), IndexerId, "Example");
            Assert.All(results, r => {
                Assert.DoesNotContain("SECRETKEY", r.ResultId, StringComparison.Ordinal);
                Assert.DoesNotContain('/', r.ResultId);
            });
        }
    }
}
