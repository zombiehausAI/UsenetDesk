using UsenetDesk.Core.Servers;
using UsenetDesk.Nntp.Connections;
using UsenetDesk.Nntp.Pooling;

namespace UsenetDesk.Nntp.Tests {
    public sealed class PoolTests {
        [Fact]
        public async Task ConnectionsAreReused() {
            await using var server = ServerFixture.WithArticles();
            await using var pool = new NntpConnectionPool(ServerFixture.EndpointFor(server), 4, 1);

            for (var i = 0; i < 5; i++) {
                await using var lease = await pool.LeaseAsync(ConnectionPurpose.Read, CancellationToken.None);
                await lease.Connection.SelectGroupAsync("test.group", CancellationToken.None);
            }

            Assert.Equal(1, server.ConnectionsAccepted);
            Assert.Equal(PostingCapability.Allowed, pool.LastCapabilities!.Posting);
        }

        [Fact]
        public async Task DownloadsLeaveConnectionsFreeForReading() {
            await using var server = ServerFixture.WithArticles();
            await using var pool = new NntpConnectionPool(ServerFixture.EndpointFor(server), 3, 1);
            Assert.Equal(2, pool.DownloadLimit);

            await using var first = await pool.LeaseAsync(ConnectionPurpose.Download, CancellationToken.None);
            await using var second = await pool.LeaseAsync(ConnectionPurpose.Download, CancellationToken.None);
            using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pool.LeaseAsync(ConnectionPurpose.Download, timeout.Token));
            await using var reader = await pool.LeaseAsync(ConnectionPurpose.Read, CancellationToken.None);
            Assert.True(reader.Connection.IsHealthy);
        }

        [Fact]
        public async Task TotalNeverExceedsTheMaximum() {
            await using var server = ServerFixture.WithArticles();
            await using var pool = new NntpConnectionPool(ServerFixture.EndpointFor(server), 2, 0);
            await using var a = await pool.LeaseAsync(ConnectionPurpose.Read, CancellationToken.None);
            await using var b = await pool.LeaseAsync(ConnectionPurpose.Read, CancellationToken.None);
            using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pool.LeaseAsync(ConnectionPurpose.Read, timeout.Token));
        }

        [Fact]
        public async Task WaitingCallerGetsTheConnectionWhenItIsReturned() {
            await using var server = ServerFixture.WithArticles();
            await using var pool = new NntpConnectionPool(ServerFixture.EndpointFor(server), 1, 0);
            var held = await pool.LeaseAsync(ConnectionPurpose.Read, CancellationToken.None);

            var waiting = pool.LeaseAsync(ConnectionPurpose.Read, CancellationToken.None);
            Assert.False(waiting.IsCompleted);
            await held.DisposeAsync();

            await using var next = await waiting.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(1, server.ConnectionsAccepted);
        }

        [Fact]
        public async Task BrokenConnectionsAreReplaced() {
            await using var server = ServerFixture.WithArticles();
            await using var pool = new NntpConnectionPool(ServerFixture.EndpointFor(server), 1, 0);
            await using (var lease = await pool.LeaseAsync(ConnectionPurpose.Read, CancellationToken.None)) {
                await lease.Connection.DisposeAsync();
            }

            await using var again = await pool.LeaseAsync(ConnectionPurpose.Read, CancellationToken.None);

            Assert.True(again.Connection.IsHealthy);
            Assert.Equal(2, server.ConnectionsAccepted);
        }

        [Fact]
        public async Task FailedSignInReleasesTheSlot() {
            await using var server = ServerFixture.WithArticles(options => {
                options.RequiredUser = "alice";
                options.RequiredPassword = "right";
            });
            await using var pool = new NntpConnectionPool(ServerFixture.EndpointFor(server, "alice", "wrong"), 1, 0);

            await Assert.ThrowsAsync<UsenetDesk.Nntp.Errors.AuthenticationFailedException>(() => pool.LeaseAsync(ConnectionPurpose.Read, CancellationToken.None));
            await Assert.ThrowsAsync<UsenetDesk.Nntp.Errors.AuthenticationFailedException>(() => pool.LeaseAsync(ConnectionPurpose.Read, CancellationToken.None));
        }
    }
}
