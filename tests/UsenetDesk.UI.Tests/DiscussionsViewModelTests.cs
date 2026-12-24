using UsenetDesk.Core.Api;
using UsenetDesk.Core.Groups;
using UsenetDesk.TestSupport;
using UsenetDesk.UI.State;

namespace UsenetDesk.UI.Tests {
    public sealed class DiscussionsViewModelTests {
        private static readonly Guid ArticleId = Guid.NewGuid();

        private static ServerDto Server() {
            return new ServerDto(Guid.NewGuid(), "S", "h", 563, true, "u", true, 0, 4, 0, false, true, default, default, string.Empty, true);
        }

        private static FakeDeskBackend Backend(GroupSection section = GroupSection.Discussions) {
            var backend = new FakeDeskBackend();
            backend.Servers.Add(Server());
            backend.Groups.Add(new GroupDto(Guid.NewGuid(), "comp.test", string.Empty, true, section, 1, null, PostingStatus.Unknown));
            var reply = new ThreadDto(Guid.NewGuid(), "Re: Hello", "b@x", DateTimeOffset.UtcNow, false, 1, []);
            backend.Threads.Add(new ThreadDto(ArticleId, "Hello", "a@x", DateTimeOffset.UtcNow, false, 2, [reply]));
            backend.Article = new ArticleContentDto(ArticleId, "<id@x>", "Hello", "a@x", DateTimeOffset.UtcNow, "comp.test", string.Empty, "body", [], string.Empty);
            return backend;
        }

        [Fact]
        public async Task WithoutAServerTheScreenAsksForSetupAndCanBeSkipped() {
            var model = new DiscussionsViewModel(new FakeDeskBackend());

            await model.InitializeAsync();
            Assert.Equal(LoadState.NoServer, model.State);

            model.SkipSetup();
            Assert.Equal(LoadState.Ready, model.State);
        }

        [Fact]
        public async Task ChoosingAGroupListsItsThreadsWithRepliesIndented() {
            var backend = Backend();
            var model = new DiscussionsViewModel(backend);
            await model.InitializeAsync();

            await model.SelectGroupAsync(backend.Groups[0].Id);

            Assert.Equal([0, 1], model.Rows.Select(r => r.Depth));
        }

        [Fact]
        public async Task OpeningAnArticleShowsItAndMarksItRead() {
            var backend = Backend();
            var model = new DiscussionsViewModel(backend);
            await model.InitializeAsync();
            await model.SelectGroupAsync(backend.Groups[0].Id);

            await model.SelectArticleAsync(ArticleId);

            Assert.Equal("body", model.Article?.Body);
            Assert.Contains((ArticleId, true), backend.MarkedRead);
        }

        [Theory]
        [InlineData(GroupSection.Discussions, false)]
        [InlineData(GroupSection.Binaries, true)]
        public async Task PicturesAreHiddenByDefaultOnlyInBinaryGroups(GroupSection section, bool hidden) {
            var backend = Backend(section);
            var model = new DiscussionsViewModel(backend);
            await model.InitializeAsync();
            await model.SelectGroupAsync(backend.Groups[0].Id);

            Assert.Equal(hidden, model.HideImagesByDefault);
        }

        [Fact]
        public async Task APostedMessageShowsAGoodNoticeThatCanBeDismissed() {
            var model = new DiscussionsViewModel(Backend());
            await model.InitializeAsync();

            model.ShowResult("Posted through S.");
            Assert.True(model.NoticeIsGood);

            model.DismissNotice();
            Assert.Equal(string.Empty, model.Notice);
        }
    }
}
