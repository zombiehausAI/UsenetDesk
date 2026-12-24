using UsenetDesk.TestSupport;
using UsenetDesk.UI.State;

namespace UsenetDesk.UI.Tests {
    public sealed class IndexerSetupViewModelTests {
        [Fact]
        public async Task NothingIsSavedWhenTheTestFails() {
            var backend = new FakeDeskBackend { TestOk = false };
            var model = new IndexerSetupViewModel(backend) { BaseUrl = "https://x.example", ApiKey = "k" };

            Assert.False(await model.SaveAsync());
            Assert.Null(backend.CreatedIndexer);
        }

        [Fact]
        public async Task AWorkingIndexerIsSaved() {
            var backend = new FakeDeskBackend();
            var model = new IndexerSetupViewModel(backend) { BaseUrl = "https://x.example", ApiKey = "k" };

            Assert.True(await model.SaveAsync());
            Assert.Equal("https://x.example", backend.CreatedIndexer?.BaseUrl);
        }

        [Fact]
        public async Task AMissingAddressIsExplained() {
            var model = new IndexerSetupViewModel(new FakeDeskBackend());

            Assert.False(await model.SaveAsync());
            Assert.Contains("address", model.Result, StringComparison.Ordinal);
        }
    }
}
