using UsenetDesk.Core.Api;
using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Indexers;
using UsenetDesk.TestSupport;
using UsenetDesk.UI.State;

namespace UsenetDesk.UI.Tests {
    public sealed class SearchViewModelTests {
        private static SearchResult Release(string title) {
            return new SearchResult(Guid.NewGuid(), "NZBgeek", "r-" + title, title, 6_100_000_000, DateTimeOffset.UtcNow.AddDays(-3), "up@example.invalid", "alt.binaries.linux", "Software", 12);
        }

        private static FakeDeskBackend WithIndexer() {
            var backend = new FakeDeskBackend();
            backend.Indexers.Add(new IndexerDto(Guid.NewGuid(), "NZBgeek", "https://x.example", true, true, 0, 1));
            return backend;
        }

        [Fact]
        public async Task WithoutAnIndexerTheReleaseTabAsksForOneButMessageSearchStillWorks() {
            var backend = new FakeDeskBackend();
            backend.Threads.Clear();
            var model = new SearchViewModel(backend);
            await model.InitializeAsync();
            Assert.Equal(SearchPhase.NoIndexers, model.Phase);

            model.SetScope(SearchScope.Messages);
            Assert.Equal(SearchPhase.Start, model.Phase);
        }

        [Fact]
        public async Task ASearchListsReleasesAndSelectsTheFirst() {
            var backend = WithIndexer();
            backend.Releases.Add(Release("ubuntu"));
            backend.Releases.Add(Release("debian"));
            var model = new SearchViewModel(backend);
            await model.InitializeAsync();
            model.Text = "  linux ";

            await model.SearchAsync();

            Assert.Equal(SearchPhase.Results, model.Phase);
            Assert.Equal("ubuntu", model.SelectedRelease?.Title);
            Assert.Equal("linux", backend.LastReleaseQuery?.Text);
        }

        [Fact]
        public async Task ACategoryFilterIsSentAsNewznabNumbers() {
            var backend = WithIndexer();
            var model = new SearchViewModel(backend);
            await model.InitializeAsync();
            model.Text = "x";
            await model.SearchAsync();

            await model.SetCategoryAsync(ReleaseCategory.Video);

            Assert.Equal([2000, 5000], backend.LastReleaseQuery?.Categories);
        }

        [Fact]
        public async Task OneFailingIndexerKeepsTheOthersResultsAndIsReported() {
            var backend = WithIndexer();
            backend.Indexers.Add(new IndexerDto(Guid.NewGuid(), "Slug", "https://y.example", true, true, 0, 1));
            backend.Releases.Add(Release("ubuntu"));
            backend.IndexerFailures["Slug"] = "timed out";
            var model = new SearchViewModel(backend) { Text = "ubuntu" };
            await model.InitializeAsync();

            await model.SearchAsync();

            Assert.Equal(SearchPhase.Results, model.Phase);
            Assert.Equal(["Slug: timed out"], model.Problems);
        }

        [Fact]
        public async Task WhenEveryIndexerFailsTheSearchIsFailedNotEmpty() {
            var backend = WithIndexer();
            backend.IndexerFailures["NZBgeek"] = "the API key was refused";
            var model = new SearchViewModel(backend) { Text = "ubuntu" };
            await model.InitializeAsync();

            await model.SearchAsync();

            Assert.Equal(SearchPhase.Failed, model.Phase);
        }

        [Fact]
        public async Task NoMatchesIsReportedAsNone() {
            var model = new SearchViewModel(WithIndexer()) { Text = "zzz" };
            await model.InitializeAsync();

            await model.SearchAsync();

            Assert.Equal(SearchPhase.None, model.Phase);
        }

        [Fact]
        public async Task DownloadingSendsTheSelectedReleaseToTheQueue() {
            var backend = WithIndexer();
            var release = Release("ubuntu");
            backend.Releases.Add(release);
            var model = new SearchViewModel(backend) { Text = "ubuntu" };
            await model.InitializeAsync();
            await model.SearchAsync();

            await model.DownloadSelectedAsync();

            var added = Assert.Single(backend.AddedReleases);
            Assert.Equal(release.ResultId, added.ResultId);
            Assert.Equal(release.IndexerId, added.IndexerId);
            Assert.True(model.NoticeIsGood);
        }

        [Fact]
        public async Task MessageSearchUsesTheLocalHeaders() {
            var backend = new FakeDeskBackend();
            var model = new SearchViewModel(backend) { Text = "async" };
            model.SetScope(SearchScope.Messages);

            await model.SearchAsync();

            Assert.Equal(SearchPhase.None, model.Phase);
            Assert.Null(backend.LastReleaseQuery);
        }

        [Fact]
        public async Task AnEmptyQueryDoesNothing() {
            var backend = WithIndexer();
            var model = new SearchViewModel(backend) { Text = "   " };
            await model.InitializeAsync();

            await model.SearchAsync();

            Assert.Equal(SearchPhase.Start, model.Phase);
            Assert.Null(backend.LastReleaseQuery);
        }
    }
}
