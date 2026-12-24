using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Newznab.Tests {
    public class RequestTests {
        [Fact]
        public void GeneralSearchEscapesTextAndAddsCategories() {
            var url = NewznabRequestBuilder.Search("k&ey", new SearchQuery("a b&c", Categories: [2040, 5000], Limit: 25));
            Assert.Equal("/api?t=search&q=a%20b%26c&cat=2040%2C5000&limit=25&apikey=k%26ey", url);
        }

        [Fact]
        public void TvSearchUsesSeasonEpisodeAndIds() {
            var url = NewznabRequestBuilder.Search("k", new SearchQuery("show", SearchKind.Tv, Season: 1, Episode: 2, TvdbId: "12345"));
            Assert.StartsWith("/api?t=tvsearch&q=show", url, StringComparison.Ordinal);
            Assert.Contains("&season=1&ep=2&tvdbid=12345", url, StringComparison.Ordinal);
        }

        [Fact]
        public void MovieSearchStripsTheImdbPrefix() {
            var url = NewznabRequestBuilder.Search("k", new SearchQuery(string.Empty, SearchKind.Movie, ImdbId: "tt0133093"));
            Assert.Contains("t=movie", url, StringComparison.Ordinal);
            Assert.Contains("imdbid=0133093", url, StringComparison.Ordinal);
        }

        [Fact]
        public void LimitIsKeptInRange() {
            Assert.Contains("limit=500", NewznabRequestBuilder.Search("k", new SearchQuery("x", Limit: 99999)), StringComparison.Ordinal);
            Assert.Contains("limit=1&", NewznabRequestBuilder.Search("k", new SearchQuery("x", Limit: -3)), StringComparison.Ordinal);
        }

        [Theory]
        [InlineData("indexer.example", "https://indexer.example")]
        [InlineData("https://indexer.example/", "https://indexer.example")]
        [InlineData("https://indexer.example/api", "https://indexer.example")]
        [InlineData("https://host.example:8443/nzb/api/", "https://host.example:8443/nzb")]
        [InlineData("http://localhost:5076", "http://localhost:5076")]
        public void AddressIsNormalised(string input, string expected) {
            Assert.True(NewznabAddress.TryNormalize(input, out var result, out _));
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData("")]
        [InlineData("http://indexer.example")]
        [InlineData("ftp://indexer.example")]
        public void BadAddressesAreRefusedWithAReason(string input) {
            Assert.False(NewznabAddress.TryNormalize(input, out _, out var problem));
            Assert.NotEmpty(problem);
        }
    }
}
