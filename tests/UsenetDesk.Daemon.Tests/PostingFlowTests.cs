using UsenetDesk.Client;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Groups;
using UsenetDesk.Core.Posting;
using UsenetDesk.Core.Servers;
using UsenetDesk.TestSupport;

namespace UsenetDesk.Daemon.Tests {
    public sealed class PostingFlowTests {
        private static readonly IdentityInput AliceInput = new("Home", "Alice Example", "alice@example.invalid", "-- Alice", IsDefault: true);

        private static async Task<(GroupDto Group, ServerDto Server, DraftDto Draft)> NewPostAsync(RunningDaemon daemon, FakeNntpServer news, bool withIdentity = true) {
            var server = await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(news), CancellationToken.None);
            await daemon.Client.Servers.TestSavedAsync(server.Id, CancellationToken.None);
            if (withIdentity) {
                await daemon.Client.Posting.CreateIdentityAsync(AliceInput, CancellationToken.None);
            }

            var group = await daemon.Client.Groups.SubscribeAsync(new SubscribeRequest("test.group", GroupSection.Discussions), CancellationToken.None);
            var draft = await daemon.Client.Posting.NewPostAsync(group.Id, CancellationToken.None);
            draft = await daemon.Client.Posting.SaveDraftAsync(draft.Id, new DraftInput(draft.Newsgroups, "Hello from the test", "A short body.", draft.IdentityId, null), CancellationToken.None);
            return (group, server, draft);
        }

        [Fact]
        public async Task FirstIdentityBecomesTheDefaultAndOnlyOneIsDefault() {
            await using var daemon = await RunningDaemon.StartAsync();

            var first = await daemon.Client.Posting.CreateIdentityAsync(AliceInput with { IsDefault = false }, CancellationToken.None);
            var second = await daemon.Client.Posting.CreateIdentityAsync(AliceInput with { Label = "Work", IsDefault = true }, CancellationToken.None);

            Assert.True(first.IsDefault);
            var listed = await daemon.Client.Posting.ListIdentitiesAsync(CancellationToken.None);
            Assert.Equal(second.Id, Assert.Single(listed, identity => identity.IsDefault).Id);
        }

        [Fact]
        public async Task BadIdentitiesAreRejected() {
            await using var daemon = await RunningDaemon.StartAsync();

            var error = await Assert.ThrowsAsync<DaemonApiException>(() => daemon.Client.Posting.CreateIdentityAsync(AliceInput with { Email = "not-an-address" }, CancellationToken.None));

            Assert.Contains("email address", error.Problem.Detail, StringComparison.Ordinal);
        }

        [Fact]
        public async Task ReplyDraftQuotesTheOriginalAndKeepsTheThreadHeaders() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (group, _, _) = await NewPostAsync(daemon, news);
            await daemon.Client.Groups.SyncAsync(group.Id, CancellationToken.None);
            var reply = (await daemon.Client.Reader.GetThreadsAsync(group.Id, 100, CancellationToken.None)).Single(thread => thread.Subject == "Linux question").Children[0];

            var draft = await daemon.Client.Posting.ReplyAsync(reply.ArticleId!.Value, CancellationToken.None);

            Assert.Equal(DraftKind.Reply, draft.Kind);
            Assert.Equal("Re: Linux question", draft.Subject);
            Assert.Equal("test.group", draft.Newsgroups);
            Assert.Equal("<root@example.com> <reply@example.com>", draft.References);
            Assert.Contains("wrote:\n> Use mount.", draft.Body, StringComparison.Ordinal);
            Assert.StartsWith("<", draft.MessageId, StringComparison.Ordinal);
        }

        [Fact]
        public async Task PreviewShowsTheArticleServerAndNoProblems() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (_, server, draft) = await NewPostAsync(daemon, news);

            var preview = await daemon.Client.Posting.PreviewAsync(draft.Id, null, CancellationToken.None);

            Assert.True(preview.CanSend);
            Assert.Equal(server.Id, preview.ServerId);
            Assert.Contains($"Message-ID: {draft.MessageId}", preview.ArticleText, StringComparison.Ordinal);
            Assert.Contains("-- \r\n-- Alice", preview.ArticleText, StringComparison.Ordinal);
            Assert.Empty(preview.Checks);
        }

        [Fact]
        public async Task SendPostsThroughTheServerWithTheDraftsMessageIdAndRemovesTheDraft() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (_, server, draft) = await NewPostAsync(daemon, news);

            var result = await daemon.Client.Posting.SendAsync(draft.Id, null, CancellationToken.None);

            Assert.Equal(draft.MessageId, result.MessageId);
            Assert.Equal(server.Id, result.ServerId);
            Assert.False(result.AlreadyThere);
            Assert.Contains($"Message-ID: {draft.MessageId}", Assert.Single(news.PostedArticles), StringComparison.Ordinal);
            Assert.Empty(await daemon.Client.Posting.ListDraftsAsync(CancellationToken.None));
        }

        [Fact]
        public async Task WithoutAnIdentitySendingIsBlockedWithAClearReason() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (_, _, draft) = await NewPostAsync(daemon, news, withIdentity: false);

            var preview = await daemon.Client.Posting.PreviewAsync(draft.Id, null, CancellationToken.None);

            Assert.False(preview.CanSend);
            Assert.Contains(preview.Checks, check => check.Severity == PostSeverity.Error && check.Message.Contains("identity", StringComparison.Ordinal));
            await Assert.ThrowsAsync<DaemonApiException>(() => daemon.Client.Posting.SendAsync(draft.Id, null, CancellationToken.None));
            Assert.Empty(news.PostedArticles);
        }

        [Fact]
        public async Task EmptyMessagesAndSubjectsAreBlocked() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (_, _, draft) = await NewPostAsync(daemon, news);
            await daemon.Client.Posting.SaveDraftAsync(draft.Id, new DraftInput("test.group", " ", "", draft.IdentityId, null), CancellationToken.None);

            var preview = await daemon.Client.Posting.PreviewAsync(draft.Id, null, CancellationToken.None);

            Assert.False(preview.CanSend);
            Assert.Contains(preview.Checks, check => check.Message.Contains("subject", StringComparison.Ordinal));
            Assert.Contains(preview.Checks, check => check.Message.Contains("empty", StringComparison.Ordinal));
        }

        [Fact]
        public async Task NoServerThatCanPostDisablesSendingAndSaysWhy() {
            await using var news = NewsFixtures.Server(options => options.GreetingCode = 201);
            await using var daemon = await RunningDaemon.StartAsync();
            var (_, _, draft) = await NewPostAsync(daemon, news);

            var preview = await daemon.Client.Posting.PreviewAsync(draft.Id, null, CancellationToken.None);

            Assert.False(preview.CanSend);
            Assert.Contains(preview.Checks, check => check.Message.Contains("No server can post", StringComparison.Ordinal));
        }

        [Fact]
        public async Task DisabledPostingNeverPostsEvenWhenTheServerAllows() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (_, server, draft) = await NewPostAsync(daemon, news);
            await daemon.Client.Servers.UpdateAsync(server.Id, NewsFixtures.Input(news) with { PostingMode = PostingMode.Disabled }, CancellationToken.None);

            var preview = await daemon.Client.Posting.PreviewAsync(draft.Id, server.Id, CancellationToken.None);

            Assert.False(preview.CanSend);
            Assert.Contains(preview.Checks, check => check.Message.Contains("turned off", StringComparison.Ordinal));
            await Assert.ThrowsAsync<DaemonApiException>(() => daemon.Client.Posting.SendAsync(draft.Id, server.Id, CancellationToken.None));
            Assert.Empty(news.PostedArticles);
        }

        [Fact]
        public async Task ForcedPostingWarnsButSends() {
            await using var news = NewsFixtures.Server(options => options.GreetingCode = 201);
            await using var daemon = await RunningDaemon.StartAsync();
            var (_, server, draft) = await NewPostAsync(daemon, news);
            await daemon.Client.Servers.UpdateAsync(server.Id, NewsFixtures.Input(news) with { PostingMode = PostingMode.Enabled }, CancellationToken.None);

            var preview = await daemon.Client.Posting.PreviewAsync(draft.Id, null, CancellationToken.None);

            Assert.True(preview.CanSend);
            Assert.Contains(preview.Checks, check => check.Severity == PostSeverity.Warning && check.Message.Contains("forced", StringComparison.Ordinal));
        }

        [Fact]
        public async Task ModeratedGroupsWarnAndGroupsThatDisallowPostingBlock() {
            await using var moderated = NewsFixtures.Server(options => options.GroupStatus = "m");
            await using var closed = NewsFixtures.Server(options => options.GroupStatus = "n");
            await using var daemon = await RunningDaemon.StartAsync();
            var (_, _, draft) = await NewPostAsync(daemon, moderated);

            var warn = await daemon.Client.Posting.PreviewAsync(draft.Id, null, CancellationToken.None);
            Assert.True(warn.CanSend);
            Assert.Contains(warn.Checks, check => check.Severity == PostSeverity.Warning && check.Message.Contains("moderated", StringComparison.Ordinal));

            var second = await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(closed, name: "Closed", priority: 5), CancellationToken.None);
            await daemon.Client.Servers.TestSavedAsync(second.Id, CancellationToken.None);
            var block = await daemon.Client.Posting.PreviewAsync(draft.Id, second.Id, CancellationToken.None);
            Assert.False(block.CanSend);
            Assert.Contains(block.Checks, check => check.Message.Contains("does not allow posting", StringComparison.Ordinal));
        }

        [Fact]
        public async Task ServerMustCarryTheGroup() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (_, _, draft) = await NewPostAsync(daemon, news);
            await daemon.Client.Posting.SaveDraftAsync(draft.Id, new DraftInput("other.group", "s", "b", draft.IdentityId, null), CancellationToken.None);

            var preview = await daemon.Client.Posting.PreviewAsync(draft.Id, null, CancellationToken.None);

            Assert.False(preview.CanSend);
            Assert.Contains(preview.Checks, check => check.Message.Contains("does not carry other.group", StringComparison.Ordinal));
        }

        [Fact]
        public async Task A440RefusalKeepsTheDraftAndShowsTheServersWordsNextToTheServer() {
            await using var news = NewsFixtures.Server(options => options.RefusePostWith = 440);
            await using var daemon = await RunningDaemon.StartAsync();
            var (_, server, draft) = await NewPostAsync(daemon, news);
            await daemon.Client.Servers.UpdateAsync(server.Id, NewsFixtures.Input(news) with { PostingMode = PostingMode.Enabled }, CancellationToken.None);

            var error = await Assert.ThrowsAsync<DaemonApiException>(() => daemon.Client.Posting.SendAsync(draft.Id, null, CancellationToken.None));

            Assert.Contains("does not allow posting", error.Problem.Detail, StringComparison.Ordinal);
            var kept = Assert.Single(await daemon.Client.Posting.ListDraftsAsync(CancellationToken.None));
            Assert.Contains("440", kept.LastError, StringComparison.Ordinal);
            Assert.Contains("440", Assert.Single(await daemon.Client.Servers.ListAsync(CancellationToken.None)).PostingReport, StringComparison.Ordinal);
        }

        [Fact]
        public async Task A441FailureKeepsTheDraftWithTheReason() {
            await using var news = NewsFixtures.Server(options => options.FailPostAfterSending = true);
            await using var daemon = await RunningDaemon.StartAsync();
            var (_, _, draft) = await NewPostAsync(daemon, news);

            await Assert.ThrowsAsync<DaemonApiException>(() => daemon.Client.Posting.SendAsync(draft.Id, null, CancellationToken.None));

            var kept = Assert.Single(await daemon.Client.Posting.ListDraftsAsync(CancellationToken.None));
            Assert.Equal(draft.MessageId, kept.MessageId);
            Assert.Contains("duplicate", kept.LastError, StringComparison.Ordinal);
        }

        [Fact]
        public async Task RetryOnAnotherServerReusesTheMessageIdAndDoesNotSwitchByItself() {
            await using var failing = NewsFixtures.Server(options => options.FailPostAfterSending = true);
            await using var working = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (_, _, draft) = await NewPostAsync(daemon, failing);
            var second = await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(working, name: "Second", priority: 9), CancellationToken.None);
            await daemon.Client.Servers.TestSavedAsync(second.Id, CancellationToken.None);

            await Assert.ThrowsAsync<DaemonApiException>(() => daemon.Client.Posting.SendAsync(draft.Id, null, CancellationToken.None));
            Assert.Empty(working.PostedArticles);

            var result = await daemon.Client.Posting.SendAsync(draft.Id, second.Id, CancellationToken.None);

            Assert.Equal(second.Id, result.ServerId);
            Assert.Contains($"Message-ID: {draft.MessageId}", Assert.Single(working.PostedArticles), StringComparison.Ordinal);
        }

        [Fact]
        public async Task RetryDoesNotDuplicateAPostThatAlreadyReachedTheServer() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var (_, _, draft) = await NewPostAsync(daemon, news);
            news.Options.FailPostAfterSending = true;
            await Assert.ThrowsAsync<DaemonApiException>(() => daemon.Client.Posting.SendAsync(draft.Id, null, CancellationToken.None));
            news.Options.FailPostAfterSending = false;
            news.Options.Articles.Add(new FakeArticle(99, draft.MessageId, "x", "me", "Tue, 22 Dec 2026 10:00:00 +0000", string.Empty, "x"));

            var result = await daemon.Client.Posting.SendAsync(draft.Id, null, CancellationToken.None);

            Assert.True(result.AlreadyThere);
            Assert.Empty(news.PostedArticles);
            Assert.Empty(await daemon.Client.Posting.ListDraftsAsync(CancellationToken.None));
        }

        [Fact]
        public async Task EditsAreAutosavedAndSurviveARestart() {
            await using var news = NewsFixtures.Server();
            var folder = RunningDaemon.NewFolder();
            Guid draftId;
            await using (var first = await RunningDaemon.StartAsync(folder, deleteFolder: false)) {
                var (_, _, draft) = await NewPostAsync(first, news);
                draftId = draft.Id;
            }

            await using var second = await RunningDaemon.StartAsync(folder);
            var restored = await second.Client.Posting.GetDraftAsync(draftId, CancellationToken.None);

            Assert.Equal("Hello from the test", restored.Subject);
            Assert.Equal("A short body.", restored.Body);
        }
    }
}
