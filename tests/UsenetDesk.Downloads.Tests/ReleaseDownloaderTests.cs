using UsenetDesk.Downloads.Engine;
using UsenetDesk.Downloads.Tools;
using UsenetDesk.Nntp.Connections;
using UsenetDesk.Nntp.Fetching;
using UsenetDesk.Nntp.Pooling;
using UsenetDesk.TestSupport;

namespace UsenetDesk.Downloads.Tests {
    public sealed class ReleaseDownloaderTests : IDisposable {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "dl-" + Guid.NewGuid().ToString("N"));

        public ReleaseDownloaderTests() {
            Directory.CreateDirectory(_root);
        }

        public void Dispose() {
            Directory.Delete(_root, true);
            GC.SuppressFinalize(this);
        }

        private string Work => Path.Combine(_root, "work");

        private string Done => Path.Combine(_root, "done");

        private DownloadPlan Plan(TestRelease release, bool unpack = false) {
            return new DownloadPlan(release.Nzb, Work, Done, null, unpack, true);
        }

        private static async Task<(DownloadSummary Summary, List<DownloadProgress> Progress)> RunAsync(FakeNntpServer server, DownloadPlan plan, CancellationToken cancellationToken = default) {
            await using var pool = new NntpConnectionPool(new NntpEndpoint("127.0.0.1", server.Port, false, string.Empty, string.Empty), 4, 0);
            var fetcher = new ArticleFetcher([new ServerPool(Guid.NewGuid(), "fake", 0, false, pool)]);
            var timeout = TimeSpan.FromSeconds(60);
            var downloader = new ReleaseDownloader(fetcher, 3, new ReleaseFinisher(new Par2Runner(ToolLocator.Par2(), timeout), new ArchiveExtractor(ToolLocator.SevenZip(), timeout)));
            var progress = new List<DownloadProgress>();
            var summary = await downloader.RunAsync(plan, new Progress<DownloadProgress>(progress.Add), cancellationToken);
            return (summary, progress);
        }

        private static FakeNntpServer Serve(TestRelease release) {
            var options = new FakeServerOptions();
            options.Articles.AddRange(release.Articles);
            return new FakeNntpServer(options);
        }

        [Fact]
        public async Task DownloadsAReleaseAndPlacesTheFiles() {
            var release = new TestRelease();
            var first = new byte[10_000];
            var second = new byte[3_000];
            new Random(1).NextBytes(first);
            new Random(2).NextBytes(second);
            release.Add("first.bin", first, 2_500);
            release.Add("second.bin", second, 1_000);
            await using var server = Serve(release);

            var (summary, progress) = await RunAsync(server, Plan(release));

            Assert.True(summary.Success, summary.Message);
            Assert.Equal(first, await File.ReadAllBytesAsync(Path.Combine(Done, "first.bin")));
            Assert.Equal(second, await File.ReadAllBytesAsync(Path.Combine(Done, "second.bin")));
            Assert.False(Directory.Exists(Work));
            Assert.Equal(13_000, progress.Where(p => p.Stage == DownloadStage.Downloading).Max(p => p.BytesDone));
            Assert.Contains(progress, p => p.Stage == DownloadStage.Finishing);
        }

        [Fact]
        public async Task MissingPartsWithoutRepairDataFailWithAClearMessage() {
            var release = new TestRelease();
            release.Add("a.bin", new byte[5_000], 1_000, 3);
            await using var server = Serve(release);

            var (summary, _) = await RunAsync(server, Plan(release));

            Assert.False(summary.Success);
            Assert.Equal(1, summary.FailedSegments);
            Assert.Contains("not available", summary.Message, StringComparison.Ordinal);
            Assert.True(Directory.Exists(Work));
        }

        [Fact]
        public async Task ANothingAvailableReleaseSaysSo() {
            var release = new TestRelease();
            release.Add("a.bin", new byte[2_000], 1_000, 1, 2);
            await using var server = Serve(release);

            var (summary, _) = await RunAsync(server, Plan(release));

            Assert.False(summary.Success);
            Assert.Contains("None of this release", summary.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task ResumesFromStoredSegmentsWithoutFetchingThemAgain() {
            var release = new TestRelease();
            var data = new byte[6_000];
            new Random(5).NextBytes(data);
            release.Add("r.bin", data, 2_000);
            await using (var first = Serve(release)) {
                var plan = Plan(release);
                var (summary, _) = await RunAsync(first, plan);
                Assert.True(summary.Success);
            }

            // Second run after a "restart": pieces 1 and 2 are already stored, only piece 3 is on the server.
            Directory.Delete(Done, true);
            var store = new Files.SegmentStore(Path.Combine(Work, "segments"));
            var file = release.Files[0];
            for (var n = 1; n <= 2; n++) {
                var begin = (n - 1) * 2_000;
                await store.SaveAsync(0, n, new Yenc.YencPart("r.bin", data.Length, n, 3, begin, data[begin..(begin + 2_000)]), CancellationToken.None);
            }

            var partial = new TestRelease();
            partial.Files.Add(file);
            partial.Articles.Add(release.Articles[2]);
            await using var second = Serve(partial);
            var (resumed, _) = await RunAsync(second, Plan(release));

            Assert.True(resumed.Success, resumed.Message);
            Assert.Equal(data, await File.ReadAllBytesAsync(Path.Combine(Done, "r.bin")));
            Assert.Equal(1, second.Commands.Count(c => c.StartsWith("BODY", StringComparison.Ordinal)));
        }

        [Fact]
        public async Task CancellingKeepsThePiecesSoTheJobCanResume() {
            var release = new TestRelease();
            release.Add("c.bin", new byte[4_000], 1_000);
            await using var server = Serve(release);
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => RunAsync(server, Plan(release), cts.Token));

            Assert.True(Directory.Exists(Work));
            Assert.False(Directory.Exists(Done));
        }

        [Fact]
        public async Task RepairsMissingPartsWithPar2AndUnpacksAnArchive() {
            var sevenZip = ToolLocator.SevenZip();
            var par2 = ToolLocator.Par2();
            Assert.SkipUnless(sevenZip is not null && par2 is not null, "7-Zip and par2 are needed");
            var source = Path.Combine(_root, "src");
            Directory.CreateDirectory(source);
            var payload = new byte[60_000];
            new Random(9).NextBytes(payload);
            await File.WriteAllBytesAsync(Path.Combine(source, "movie.bin"), payload);
            var made = await ExternalProcess.RunAsync(sevenZip, ["a", "-mx0", "pack.7z", "movie.bin"], source, TimeSpan.FromSeconds(60), CancellationToken.None);
            Assert.Equal(0, made.ExitCode);
            var recovery = await ExternalProcess.RunAsync(par2, ["c", "-q", "-r30", "pack.par2", "pack.7z"], source, TimeSpan.FromSeconds(60), CancellationToken.None);
            Assert.Equal(0, recovery.ExitCode);

            var release = new TestRelease();
            release.Add("pack.7z", await File.ReadAllBytesAsync(Path.Combine(source, "pack.7z")), 10_000, 2);
            foreach (var par in Directory.GetFiles(source, "*.par2")) {
                release.Add(Path.GetFileName(par), await File.ReadAllBytesAsync(par), 20_000);
            }

            await using var server = Serve(release);
            var (summary, _) = await RunAsync(server, Plan(release, unpack: true));

            Assert.True(summary.Success, summary.Message);
            Assert.Equal(1, summary.FailedSegments);
            Assert.Equal(Par2Outcome.Repaired, summary.Par2);
            Assert.Equal(payload, await File.ReadAllBytesAsync(Path.Combine(Done, "movie.bin")));
            Assert.Empty(Directory.GetFiles(Done, "*.7z"));
            Assert.Empty(Directory.GetFiles(Done, "*.par2"));
        }
    }
}
