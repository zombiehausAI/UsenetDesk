using UsenetDesk.Client;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Downloads;
using UsenetDesk.Downloads.Nzb;
using UsenetDesk.TestSupport;

namespace UsenetDesk.Daemon.Tests {
    public sealed class DownloadApiTests {
        private static byte[] ToNzb(NzbDocument nzb) {
            var files = string.Concat(nzb.Files.Select(file => $"<file poster=\"p\" date=\"1772530800\" subject=\"{System.Security.SecurityElement.Escape(file.Subject)}\"><groups><group>alt.binaries.test</group></groups><segments>"
                + string.Concat(file.Segments.Select(s => $"<segment bytes=\"{s.Bytes}\" number=\"{s.Number}\">{s.MessageId}</segment>")) + "</segments></file>"));
            return System.Text.Encoding.UTF8.GetBytes($"<?xml version=\"1.0\"?><nzb xmlns=\"http://www.newzbin.com/DTD/2003/nzb\"><head><meta type=\"title\">My Release</meta></head>{files}</nzb>");
        }

        private static async Task<DownloadDto> WaitForAsync(DaemonClient client, Guid id, Func<DownloadDto, bool> done) {
            for (var i = 0; i < 200; i++) {
                var job = (await client.Downloads.ListAsync(CancellationToken.None)).FirstOrDefault(j => j.Id == id);
                if (job is not null && done(job)) {
                    return job;
                }

                await Task.Delay(100);
            }

            throw new TimeoutException("The download did not reach the expected state.");
        }

        private static async Task<(FakeNntpServer Server, TestRelease Release, byte[] Data)> NewsAsync(params int[] withheld) {
            var release = new TestRelease();
            var data = new byte[20_000];
            new Random(11).NextBytes(data);
            release.Add("clip.bin", data, 5_000, withheld);
            var options = new FakeServerOptions();
            options.Articles.AddRange(release.Articles);
            return (new FakeNntpServer(options), release, data);
        }

        [Fact]
        public async Task QueuedDownloadRunsToCompletionAndLandsInTheDownloadsFolder() {
            var (news, release, data) = await NewsAsync();
            await using var _ = news;
            await using var daemon = await RunningDaemon.StartAsync();
            await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(news), CancellationToken.None);

            var added = await daemon.Client.Downloads.AddAsync(new AddDownloadRequest(ToNzb(release.Nzb), null, null), CancellationToken.None);
            var finished = await WaitForAsync(daemon.Client, added.Id, j => j.State is DownloadState.Completed or DownloadState.Failed);

            Assert.Equal(DownloadState.Completed, finished.State);
            Assert.Equal("My Release", added.Name);
            Assert.Equal(data, await File.ReadAllBytesAsync(Path.Combine(finished.ResultPath, "clip.bin")));
            Assert.StartsWith(daemon.Folder.DownloadsDirectory, finished.ResultPath, StringComparison.Ordinal);
            Assert.False(Directory.Exists(Path.Combine(daemon.Folder.IncompleteDirectory, added.Id.ToString("N"))));
        }

        [Fact]
        public async Task FailedDownloadExplainsWhyAndCanBeRemoved() {
            var (news, release, _) = await NewsAsync(2);
            await using var _ = news;
            await using var daemon = await RunningDaemon.StartAsync();
            await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(news), CancellationToken.None);

            var added = await daemon.Client.Downloads.AddAsync(new AddDownloadRequest(ToNzb(release.Nzb), "Broken", null), CancellationToken.None);
            var finished = await WaitForAsync(daemon.Client, added.Id, j => j.State == DownloadState.Failed);

            Assert.Contains("not available", finished.Message, StringComparison.Ordinal);
            await daemon.Client.Downloads.RemoveAsync(added.Id, false, CancellationToken.None);
            Assert.Empty(await daemon.Client.Downloads.ListAsync(CancellationToken.None));
            Assert.False(Directory.Exists(Path.Combine(daemon.Folder.IncompleteDirectory, added.Id.ToString("N"))));
        }

        [Fact]
        public async Task BadNzbIsRefusedUpFront() {
            await using var daemon = await RunningDaemon.StartAsync();
            var ex = await Assert.ThrowsAsync<DaemonApiException>(() => daemon.Client.Downloads.AddAsync(new AddDownloadRequest("<html/>"u8.ToArray(), null, null), CancellationToken.None));
            Assert.Contains("NZB", ex.Problem.Detail, StringComparison.Ordinal);
            Assert.Empty(await daemon.Client.Downloads.ListAsync(CancellationToken.None));
        }

        [Fact]
        public async Task PausedDownloadCanBeResumedAndFinishes() {
            var (news, release, _) = await NewsAsync();
            await using var _ = news;
            await using var daemon = await RunningDaemon.StartAsync();

            var added = await daemon.Client.Downloads.AddAsync(new AddDownloadRequest(ToNzb(release.Nzb), null, null), CancellationToken.None);
            await daemon.Client.Downloads.PauseAsync(added.Id, CancellationToken.None);
            await Task.Delay(300);

            // No server was set up, so the job fails or stays paused; either way it must be resumable once a server exists.
            await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(news), CancellationToken.None);
            await WaitForAsync(daemon.Client, added.Id, j => j.State is DownloadState.Paused or DownloadState.Failed);
            await daemon.Client.Downloads.ResumeAsync(added.Id, CancellationToken.None);
            var finished = await WaitForAsync(daemon.Client, added.Id, j => j.State is DownloadState.Completed);

            Assert.Equal(DownloadState.Completed, finished.State);
        }

        [Fact]
        public async Task NzbPasswordIsStoredEncrypted() {
            var (news, release, _) = await NewsAsync();
            await using var _ = news;
            await using var daemon = await RunningDaemon.StartAsync();
            await daemon.Client.Servers.CreateAsync(NewsFixtures.Input(news), CancellationToken.None);

            var added = await daemon.Client.Downloads.AddAsync(new AddDownloadRequest(ToNzb(release.Nzb), null, "hunter2-archive-pw"), CancellationToken.None);
            await WaitForAsync(daemon.Client, added.Id, j => j.State == DownloadState.Completed);

            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Assert.DoesNotContain("hunter2-archive-pw", System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(daemon.Folder.DatabaseFile)), StringComparison.Ordinal);
        }
    }
}
