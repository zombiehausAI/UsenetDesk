using UsenetDesk.TestSupport;
using UsenetDesk.UI.State;

namespace UsenetDesk.UI.Tests {
    public sealed class ServerSetupViewModelTests {
        [Fact]
        public async Task NothingIsSavedWhenTheConnectionTestFails() {
            var backend = new FakeDeskBackend { TestOk = false };
            var model = new ServerSetupViewModel(backend) { Host = "news.example.com" };

            Assert.False(await model.SaveAsync());
            Assert.Null(backend.CreatedServer);
            Assert.False(model.ResultIsGood);
        }

        [Fact]
        public async Task AWorkingServerIsSaved() {
            var backend = new FakeDeskBackend();
            var model = new ServerSetupViewModel(backend) { Host = "news.example.com", Username = "u", Password = "p" };

            Assert.True(await model.SaveAsync());
            Assert.Equal("news.example.com", backend.CreatedServer?.Host);
        }

        [Fact]
        public async Task AMissingHostIsExplainedWithoutCallingTheServer() {
            var backend = new FakeDeskBackend();
            var model = new ServerSetupViewModel(backend);

            Assert.False(await model.SaveAsync());
            Assert.Contains("server address", model.Result, StringComparison.Ordinal);
        }
    }
}
