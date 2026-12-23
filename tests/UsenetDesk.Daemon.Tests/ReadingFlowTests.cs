using UsenetDesk.Client;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Config;
using UsenetDesk.Core.Groups;
using UsenetDesk.Core.Retention;
using UsenetDesk.TestSupport;

namespace UsenetDesk.Daemon.Tests {
    public sealed class ReadingFlowTests {
        private static async Task<(GroupDto Group, ServerDto Server)> SetUpAsync(RunningDaemon daemon, FakeNntpServer news) {
            var server = await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(news), CancellationToken.None);
            var group = await daemon.Client.Groups.SubscribeAsync(new SubscribeRequest("test.group", GroupSection.Discussions), CancellationToken.None);
            return (group, server);
        }

        [Fact]
        public async Task SyncStoresHeadersAndASecondSyncAddsNothing() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (group, _) = await SetUpAsync(daemon, news);

            var first = await daemon.Client.Groups.SyncAsync(group.Id, CancellationToken.None);
            var second = await daemon.Client.Groups.SyncAsync(group.Id, CancellationToken.None);

            Assert.Equal(3, first.NewArticles);
            Assert.Empty(first.Problems);
            Assert.Equal(0, second.NewArticles);
        }

        [Fact]
        public async Task ThreadsNestRepliesAndStripTerminalEscapes() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (group, _) = await SetUpAsync(daemon, news);
            await daemon.Client.Groups.SyncAsync(group.Id, CancellationToken.None);

            var threads = await daemon.Client.Reader.GetThreadsAsync(group.Id, 100, CancellationToken.None);

            Assert.Equal(2, threads.Count);
            var question = threads.Single(thread => thread.Subject == "Linux question");
            Assert.Equal("Re: Linux question", Assert.Single(question.Children).Subject);
            Assert.Contains(threads, thread => thread.Subject == "Other topic red");
            Assert.DoesNotContain(threads, thread => thread.Subject.Contains('\u001b', StringComparison.Ordinal));
        }

        [Fact]
        public async Task ArticleContentIsDecodedTextWithItsHeaders() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (group, _) = await SetUpAsync(daemon, news);
            await daemon.Client.Groups.SyncAsync(group.Id, CancellationToken.None);
            var reply = (await daemon.Client.Reader.GetThreadsAsync(group.Id, 100, CancellationToken.None)).Single(thread => thread.Subject == "Linux question").Children[0];

            var content = await daemon.Client.Reader.GetArticleAsync(reply.ArticleId!.Value, CancellationToken.None);

            Assert.Equal("Re: Linux question", content.Subject);
            Assert.Contains("Use mount.", content.Body, StringComparison.Ordinal);
            Assert.Contains(".dotted", content.Body, StringComparison.Ordinal);
            Assert.Equal("<reply@example.com>", content.MessageId);
            Assert.Contains("Bob", content.From, StringComparison.Ordinal);
            Assert.Empty(content.Attachments);
        }

        [Fact]
        public async Task UnreadCountsFollowReadMarks() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (group, _) = await SetUpAsync(daemon, news);
            await daemon.Client.Groups.SyncAsync(group.Id, CancellationToken.None);

            Assert.Equal(3, Assert.Single(await daemon.Client.Groups.ListAsync(CancellationToken.None)).Unread);
            var thread = (await daemon.Client.Reader.GetThreadsAsync(group.Id, 100, CancellationToken.None))[0];
            await daemon.Client.Reader.MarkReadAsync([thread.ArticleId!.Value], true, CancellationToken.None);

            Assert.Equal(2, Assert.Single(await daemon.Client.Groups.ListAsync(CancellationToken.None)).Unread);
        }

        [Fact]
        public async Task SearchFindsStoredHeaders() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (group, _) = await SetUpAsync(daemon, news);
            await daemon.Client.Groups.SyncAsync(group.Id, CancellationToken.None);

            var results = await daemon.Client.Reader.SearchAsync("linux", 20, CancellationToken.None);

            Assert.Equal(2, results.Count);
            Assert.All(results, result => Assert.Contains("Linux", result.Subject, StringComparison.Ordinal));
        }

        [Fact]
        public async Task ArticlesOlderThanTheRetentionPeriodAreNotStored() {
            var folder = RunningDaemon.NewFolder();
            new BootstrapConfigStore(folder).Save(new BootstrapConfig { DefaultRetention = new RetentionPeriod(3, RetentionUnit.Days) });
            await using var news = NewsFixtures.Server(options => options.Articles.Add(
                new FakeArticle(4, "<ancient@example.com>", "Ancient post", "Dave <dave@example.com>", NewsFixtures.Date(40), string.Empty, "old")));
            await using var daemon = await RunningDaemon.StartAsync(folder);
            var (group, _) = await SetUpAsync(daemon, news);

            var result = await daemon.Client.Groups.SyncAsync(group.Id, CancellationToken.None);

            Assert.Equal(3, result.NewArticles);
            Assert.DoesNotContain(await daemon.Client.Reader.SearchAsync("ancient", 20, CancellationToken.None), found => found.MessageId == "<ancient@example.com>");
        }

        [Fact]
        public async Task GroupOverrideKeepsOlderHeadersThanTheDefault() {
            var folder = RunningDaemon.NewFolder();
            new BootstrapConfigStore(folder).Save(new BootstrapConfig { DefaultRetention = new RetentionPeriod(3, RetentionUnit.Days) });
            await using var news = NewsFixtures.Server(options => options.Articles.Add(
                new FakeArticle(4, "<ancient@example.com>", "Ancient post", "Dave <dave@example.com>", NewsFixtures.Date(40), string.Empty, "old")));
            await using var daemon = await RunningDaemon.StartAsync(folder);
            var (group, _) = await SetUpAsync(daemon, news);
            await daemon.Client.Groups.SetRetentionAsync(group.Id, new RetentionPeriod(1, RetentionUnit.Years), CancellationToken.None);

            var result = await daemon.Client.Groups.SyncAsync(group.Id, CancellationToken.None);

            Assert.Equal(4, result.NewArticles);
        }

        [Fact]
        public async Task SameArticleOnTwoServersAppearsOnce() {
            await using var first = NewsFixtures.Server();
            await using var second = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (group, _) = await SetUpAsync(daemon, first);
            await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(second, name: "Backup", priority: 2), CancellationToken.None);

            var result = await daemon.Client.Groups.SyncAsync(group.Id, CancellationToken.None);

            Assert.Equal(3, result.NewArticles);
            Assert.Equal(2, (await daemon.Client.Reader.GetThreadsAsync(group.Id, 100, CancellationToken.None)).Count);
        }

        [Fact]
        public async Task OneFailingServerIsReportedWithoutStoppingTheOthers() {
            var broken = NewsFixtures.Server();
            await using var good = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(broken, name: "Broken", priority: 1), CancellationToken.None);
            await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(good, name: "Good", priority: 2), CancellationToken.None);
            var group = await daemon.Client.Groups.SubscribeAsync(new SubscribeRequest("test.group", GroupSection.Discussions), CancellationToken.None);
            await broken.DisposeAsync();

            var result = await daemon.Client.Groups.SyncAsync(group.Id, CancellationToken.None);

            Assert.Equal(3, result.NewArticles);
            Assert.Contains(result.Problems, problem => problem.StartsWith("Broken:", StringComparison.Ordinal));
        }

        [Fact]
        public async Task ArticleFallsBackToAnotherServerWhenTheFirstLacksIt() {
            await using var empty = NewsFixtures.Server();
            await using var full = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (group, _) = await SetUpAsync(daemon, full);
            await daemon.Client.Groups.SyncAsync(group.Id, CancellationToken.None);
            empty.Options.Articles.Clear();
            await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(empty, name: "Empty", priority: 0), CancellationToken.None);
            var thread = (await daemon.Client.Reader.GetThreadsAsync(group.Id, 100, CancellationToken.None)).First(candidate => candidate.Subject == "Linux question");

            var content = await daemon.Client.Reader.GetArticleAsync(thread.ArticleId!.Value, CancellationToken.None);

            Assert.Contains("mount a disk", content.Body, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SyncWithoutAnyServerSaysWhatToDo() {
            await using var daemon = await RunningDaemon.StartAsync();
            var group = await daemon.Client.Groups.SubscribeAsync(new SubscribeRequest("test.group", GroupSection.Discussions), CancellationToken.None);

            var error = await Assert.ThrowsAsync<DaemonApiException>(() => daemon.Client.Groups.SyncAsync(group.Id, CancellationToken.None));

            Assert.Contains("Add one in Settings", error.Problem.Detail, StringComparison.Ordinal);
        }

        [Fact]
        public async Task BadGroupNamesAreRefused() {
            await using var daemon = await RunningDaemon.StartAsync();

            var error = await Assert.ThrowsAsync<DaemonApiException>(() => daemon.Client.Groups.SubscribeAsync(new SubscribeRequest("bad name; drop", GroupSection.Discussions), CancellationToken.None));

            Assert.Equal(System.Net.HttpStatusCode.BadRequest, error.Status);
        }
    }
}
