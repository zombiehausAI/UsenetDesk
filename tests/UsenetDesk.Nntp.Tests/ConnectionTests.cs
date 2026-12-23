using UsenetDesk.Core.Servers;
using UsenetDesk.Nntp.Connections;
using UsenetDesk.Nntp.Errors;

namespace UsenetDesk.Nntp.Tests {
    public sealed class ConnectionTests {
        [Fact]
        public async Task GreetingAndCapabilitiesAreRead() {
            await using var server = ServerFixture.WithArticles();
            await using var connection = await ServerFixture.ConnectAsync(server);

            Assert.Equal(200, connection.Greeting.Code);
            Assert.Equal(PostingCapability.Allowed, connection.Capabilities!.Posting);
            Assert.True(connection.Capabilities.AdvertisesOver);
        }

        [Fact]
        public async Task ProhibitedGreetingMeansNoPosting() {
            await using var server = ServerFixture.WithArticles(options => options.GreetingCode = 201);
            await using var connection = await ServerFixture.ConnectAsync(server);

            Assert.Equal(PostingCapability.Prohibited, connection.Capabilities!.Posting);
            Assert.Contains("not allowed", connection.Capabilities.PostingReport, StringComparison.Ordinal);
        }

        [Fact]
        public async Task ServerWithoutPostCapabilityIsProhibited() {
            await using var server = ServerFixture.WithArticles(options => options.Capabilities = ["VERSION 2", "READER", "OVER"]);
            await using var connection = await ServerFixture.ConnectAsync(server);

            Assert.Equal(PostingCapability.Prohibited, connection.Capabilities!.Posting);
        }

        [Fact]
        public async Task OldServerWithoutCapabilitiesFallsBackToTheGreeting() {
            await using var server = ServerFixture.WithArticles(options => options.Capabilities = null);
            await using var connection = await ServerFixture.ConnectAsync(server);

            Assert.False(connection.Capabilities!.CapabilitiesKnown);
            Assert.Equal(PostingCapability.Allowed, connection.Capabilities.Posting);
        }

        [Fact]
        public async Task SignInWorksWithTheRightPassword() {
            await using var server = ServerFixture.WithArticles(options => {
                options.RequiredUser = "alice";
                options.RequiredPassword = "s3cret";
            });
            await using var connection = await ServerFixture.ConnectAsync(server, "alice", "s3cret");

            var group = await connection.SelectGroupAsync("test.group", CancellationToken.None);

            Assert.Equal(3, group.High);
        }

        [Fact]
        public async Task WrongPasswordGivesAFriendlyError() {
            await using var server = ServerFixture.WithArticles(options => {
                options.RequiredUser = "alice";
                options.RequiredPassword = "s3cret";
            });
            var endpoint = ServerFixture.EndpointFor(server, "alice", "wrong");
            await using var connection = await NntpConnection.ConnectAsync(endpoint, CancellationToken.None);

            var error = await Assert.ThrowsAsync<AuthenticationFailedException>(() => connection.SignInAsync(endpoint, CancellationToken.None));

            Assert.Contains("username or password", error.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("wrong", error.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task PasswordIsNeverSentOverAnUnencryptedLinkToAnotherHost() {
            var endpoint = new NntpEndpoint("news.example.invalid", 119, UseTls: false, "alice", "s3cret");
            await using var server = ServerFixture.WithArticles();
            await using var connection = await NntpConnection.ConnectAsync(ServerFixture.EndpointFor(server), CancellationToken.None);

            await Assert.ThrowsAsync<InsecureCredentialsException>(() => connection.SignInAsync(endpoint, CancellationToken.None));
            Assert.DoesNotContain(server.Commands, command => command.StartsWith("AUTHINFO", StringComparison.Ordinal));
        }

        [Fact]
        public async Task UnreachablePortGivesAFriendlyError() {
            var endpoint = new NntpEndpoint("127.0.0.1", 1, UseTls: false, string.Empty, string.Empty);

            var error = await Assert.ThrowsAsync<NntpException>(() => NntpConnection.ConnectAsync(endpoint, CancellationToken.None));

            Assert.Contains("Could not connect", error.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task UnknownGroupIsReported() {
            await using var server = ServerFixture.WithArticles();
            await using var connection = await ServerFixture.ConnectAsync(server);

            await Assert.ThrowsAsync<NoSuchGroupException>(() => connection.SelectGroupAsync("no.such.group", CancellationToken.None));
        }

        [Fact]
        public async Task InvalidGroupNamesNeverReachTheServer() {
            await using var server = ServerFixture.WithArticles();
            await using var connection = await ServerFixture.ConnectAsync(server);

            await Assert.ThrowsAsync<ArgumentException>(() => connection.SelectGroupAsync("bad group\r\nPOST", CancellationToken.None));
            Assert.DoesNotContain(server.Commands, command => command.StartsWith("GROUP bad", StringComparison.Ordinal));
        }

        [Fact]
        public async Task OverviewIsFetchedByRange() {
            await using var server = ServerFixture.WithArticles();
            await using var connection = await ServerFixture.ConnectAsync(server);
            await connection.SelectGroupAsync("test.group", CancellationToken.None);

            var (headers, skipped) = await connection.GetOverviewAsync(2, 3, CancellationToken.None);

            Assert.Equal(0, skipped);
            Assert.Equal(["<two@example.com>", "<three@example.com>"], headers.Select(header => header.MessageId));
            Assert.Equal("<one@example.com>", headers[0].References);
        }

        [Fact]
        public async Task OverviewFallsBackToXoverOnOldServers() {
            await using var server = ServerFixture.WithArticles(options => options.OnlyXover = true);
            await using var connection = await ServerFixture.ConnectAsync(server);
            await connection.SelectGroupAsync("test.group", CancellationToken.None);

            var (headers, _) = await connection.GetOverviewAsync(1, 3, CancellationToken.None);

            Assert.Equal(3, headers.Count);
            Assert.Contains("XOVER 1-3", server.Commands);
        }

        [Fact]
        public async Task EmptyRangeIsNotAnError() {
            await using var server = ServerFixture.WithArticles();
            await using var connection = await ServerFixture.ConnectAsync(server);
            await connection.SelectGroupAsync("test.group", CancellationToken.None);

            var (headers, _) = await connection.GetOverviewAsync(100, 200, CancellationToken.None);

            Assert.Empty(headers);
            Assert.True(connection.IsHealthy);
        }

        [Fact]
        public async Task ArticleBodyKeepsDottedLines() {
            await using var server = ServerFixture.WithArticles();
            await using var connection = await ServerFixture.ConnectAsync(server);

            var body = System.Text.Encoding.UTF8.GetString(await connection.GetBodyAsync("<one@example.com>", CancellationToken.None));

            Assert.Equal("First body\r\n.dotted line\r\nlast\r\n", body);
        }

        [Fact]
        public async Task FullArticleContainsHeadersAndBody() {
            await using var server = ServerFixture.WithArticles();
            await using var connection = await ServerFixture.ConnectAsync(server);

            var article = System.Text.Encoding.UTF8.GetString(await connection.GetArticleAsync("<two@example.com>", CancellationToken.None));

            Assert.Contains("Message-ID: <two@example.com>", article, StringComparison.Ordinal);
            Assert.EndsWith("Second body\r\n", article, StringComparison.Ordinal);
        }

        [Fact]
        public async Task MissingArticleIs430AndTheConnectionStaysUsable() {
            await using var server = ServerFixture.WithArticles();
            await using var connection = await ServerFixture.ConnectAsync(server);

            await Assert.ThrowsAsync<ArticleNotFoundException>(() => connection.GetBodyAsync("<missing@example.com>", CancellationToken.None));

            Assert.True(connection.IsHealthy);
            Assert.True(await connection.ExistsAsync("<one@example.com>", CancellationToken.None));
            Assert.False(await connection.ExistsAsync("<missing@example.com>", CancellationToken.None));
        }

        [Fact]
        public async Task ListActiveReportsGroupStatus() {
            await using var server = ServerFixture.WithArticles(options => options.GroupStatus = "m");
            await using var connection = await ServerFixture.ConnectAsync(server);

            var groups = await connection.ListActiveAsync("test.*", CancellationToken.None);

            Assert.Equal(UsenetDesk.Core.Groups.PostingStatus.Moderated, groups.Single().Status);
        }

        [Fact]
        public async Task PostSendsTheArticleDotStuffed() {
            await using var server = ServerFixture.WithArticles();
            await using var connection = await ServerFixture.ConnectAsync(server);

            await connection.PostAsync("From: me@example.com\nNewsgroups: test.group\nSubject: hi\nMessage-ID: <post1@example.com>\n\n.starts with dot\nend", CancellationToken.None);

            var posted = Assert.Single(server.PostedArticles);
            Assert.Contains("Message-ID: <post1@example.com>", posted, StringComparison.Ordinal);
            Assert.Contains("\r\n.starts with dot\r\n", posted, StringComparison.Ordinal);
        }

        [Fact]
        public async Task PostRefusedWith440ExplainsAndKeepsTheConnection() {
            await using var server = ServerFixture.WithArticles(options => options.RefusePostWith = 440);
            await using var connection = await ServerFixture.ConnectAsync(server);

            var error = await Assert.ThrowsAsync<PostingRefusedException>(() => connection.PostAsync("Subject: x\n\nbody", CancellationToken.None));

            Assert.Equal(440, error.Code);
            Assert.Contains("does not allow posting", error.Message, StringComparison.Ordinal);
            Assert.True(connection.IsHealthy);
        }

        [Fact]
        public async Task PostRejectedWith441KeepsTheServersReason() {
            await using var server = ServerFixture.WithArticles(options => options.FailPostAfterSending = true);
            await using var connection = await ServerFixture.ConnectAsync(server);

            var error = await Assert.ThrowsAsync<PostingRefusedException>(() => connection.PostAsync("Subject: x\n\nbody", CancellationToken.None));

            Assert.Equal(441, error.Code);
            Assert.Contains("duplicate", error.ServerText, StringComparison.Ordinal);
            Assert.Empty(server.PostedArticles);
        }

        [Fact]
        public async Task LostConnectionMarksItUnhealthy() {
            var server = ServerFixture.WithArticles();
            await using var connection = await ServerFixture.ConnectAsync(server);
            await server.DisposeAsync();
            await connection.QuitAsync();

            await Assert.ThrowsAnyAsync<NntpException>(() => connection.GetBodyAsync("<one@example.com>", CancellationToken.None));

            Assert.False(connection.IsHealthy);
        }
    }
}
