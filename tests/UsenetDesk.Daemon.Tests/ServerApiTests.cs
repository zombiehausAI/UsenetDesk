using UsenetDesk.Client;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Servers;
using UsenetDesk.Security;

namespace UsenetDesk.Daemon.Tests {
    public sealed class ServerApiTests {
        [Fact]
        public async Task ServerIsSavedAndListedWithoutItsPassword() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();

            var created = await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(news, password: "hunter2", username: "alice"), CancellationToken.None);
            var listed = await daemon.Client.Servers.ListAsync(CancellationToken.None);

            Assert.True(created.HasPassword);
            Assert.Equal(created.Id, Assert.Single(listed).Id);
            Assert.DoesNotContain("hunter2", System.Text.Json.JsonSerializer.Serialize(listed), StringComparison.Ordinal);
        }

        [Fact]
        public async Task PasswordIsStoredEncryptedNotAsText() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();

            await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(news, password: "hunter2"), CancellationToken.None);

            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            var raw = File.ReadAllBytes(daemon.Folder.DatabaseFile);
            Assert.DoesNotContain("hunter2", System.Text.Encoding.Latin1.GetString(raw), StringComparison.Ordinal);
        }

        [Fact]
        public async Task TestConnectionExplainsPostingForAGoodServer() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();

            var result = await daemon.Client.Servers.TestAsync(NewsFixtures.Input(news), CancellationToken.None);

            Assert.True(result.Ok);
            Assert.Equal(PostingCapability.Allowed, result.PostingCapability);
            Assert.Contains("Posting is allowed", result.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task TestConnectionReportsAWrongPasswordWithoutEchoingIt() {
            await using var news = NewsFixtures.Server(options => {
                options.RequiredUser = "alice";
                options.RequiredPassword = "right";
            });
            await using var daemon = await RunningDaemon.StartAsync();

            var result = await daemon.Client.Servers.TestAsync(NewsFixtures.Input(news, username: "alice", password: "wrongpass"), CancellationToken.None);

            Assert.False(result.Ok);
            Assert.Contains("username or password", result.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("wrongpass", result.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SavedServerTestRecordsWhatTheServerReportedAboutPosting() {
            await using var news = NewsFixtures.Server(options => options.GreetingCode = 201);
            await using var daemon = await RunningDaemon.StartAsync();
            var created = await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(news), CancellationToken.None);

            await daemon.Client.Servers.TestSavedAsync(created.Id, CancellationToken.None);

            var saved = Assert.Single(await daemon.Client.Servers.ListAsync(CancellationToken.None));
            Assert.Equal(PostingCapability.Prohibited, saved.PostingCapability);
            Assert.False(saved.CanPost);
            Assert.Contains("not allowed", saved.PostingReport, StringComparison.Ordinal);
        }

        [Fact]
        public async Task EnabledPostingModeOverridesAProhibitedServer() {
            await using var news = NewsFixtures.Server(options => options.GreetingCode = 201);
            await using var daemon = await RunningDaemon.StartAsync();
            var created = await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(news) with { PostingMode = PostingMode.Enabled }, CancellationToken.None);

            await daemon.Client.Servers.TestSavedAsync(created.Id, CancellationToken.None);

            var saved = Assert.Single(await daemon.Client.Servers.ListAsync(CancellationToken.None));
            Assert.True(saved.CanPost);
            Assert.Equal(PostingCapability.Prohibited, saved.PostingCapability);
        }

        [Fact]
        public async Task BadSettingsAreRejectedWithAHelpfulMessage() {
            await using var daemon = await RunningDaemon.StartAsync();
            var input = new ServerInput("x", "news example.com", 563, true, string.Empty, null, 1, 4, 1, false, true, PostingMode.Auto);

            var error = await Assert.ThrowsAsync<DaemonApiException>(() => daemon.Client.Servers.CreateAsync(input, CancellationToken.None));

            Assert.Equal(System.Net.HttpStatusCode.BadRequest, error.Status);
            Assert.Contains("without spaces", error.Problem.Detail, StringComparison.Ordinal);
        }

        [Fact]
        public async Task UpdateKeepsThePasswordUnlessANewOneIsGiven() {
            await using var news = NewsFixtures.Server(options => {
                options.RequiredUser = "alice";
                options.RequiredPassword = "s3cret";
            });
            await using var daemon = await RunningDaemon.StartAsync();
            var created = await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(news, username: "alice", password: "s3cret"), CancellationToken.None);

            await daemon.Client.Servers.UpdateAsync(created.Id, NewsFixtures.Input(news, name: "Renamed", username: "alice"), CancellationToken.None);
            var test = await daemon.Client.Servers.TestSavedAsync(created.Id, CancellationToken.None);

            Assert.True(test.Ok);
            Assert.Equal("Renamed", Assert.Single(await daemon.Client.Servers.ListAsync(CancellationToken.None)).Name);
        }

        [Fact]
        public async Task LockedSecretsAreReportedAsLockedNotAsACrash() {
            var folder = RunningDaemon.NewFolder();
            new MasterKeyFile(folder.MasterKeyFile, new Argon2Parameters(64, 1, 1)).LoadOrCreate("open sesame");
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync(folder);

            var error = await Assert.ThrowsAsync<DaemonApiException>(() => daemon.Client.Servers.CreateAsync(NewsFixtures.Input(news, password: "pw"), CancellationToken.None));

            Assert.True(error.IsLocked);
            Assert.Contains("passphrase", error.Problem.Detail, StringComparison.Ordinal);
        }

        [Fact]
        public async Task DeletingAServerRemovesItsArticles() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var server = await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(news), CancellationToken.None);
            var group = await daemon.Client.Groups.SubscribeAsync(new SubscribeRequest("test.group", UsenetDesk.Core.Groups.GroupSection.Discussions), CancellationToken.None);
            await daemon.Client.Groups.SyncAsync(group.Id, CancellationToken.None);

            await daemon.Client.Servers.DeleteAsync(server.Id, CancellationToken.None);

            Assert.Empty(await daemon.Client.Servers.ListAsync(CancellationToken.None));
            Assert.Empty(await daemon.Client.Reader.GetThreadsAsync(group.Id, 100, CancellationToken.None));
        }

        [Fact]
        public async Task BrowsingListsGroupsAndMarksSubscribedOnes() {
            await using var news = NewsFixtures.Server();
            await using var daemon = await RunningDaemon.StartAsync();
            var server = await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(news), CancellationToken.None);
            await daemon.Client.Groups.SubscribeAsync(new SubscribeRequest("test.group", UsenetDesk.Core.Groups.GroupSection.Discussions), CancellationToken.None);

            var found = await daemon.Client.Servers.BrowseGroupsAsync(server.Id, "test.*", CancellationToken.None);

            var group = Assert.Single(found);
            Assert.Equal("test.group", group.Name);
            Assert.True(group.Subscribed);
        }
    }
}
