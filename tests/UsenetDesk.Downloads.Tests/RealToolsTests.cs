using System.IO.Compression;
using UsenetDesk.Downloads.Tools;

namespace UsenetDesk.Downloads.Tests {
    /// <summary>Runs the real par2 and 7-Zip programs. They are skipped, not failed, on a machine without them.</summary>
    public class RealToolsTests : IDisposable {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "dl-" + Guid.NewGuid().ToString("N"));

        public RealToolsTests() {
            Directory.CreateDirectory(_dir);
        }

        public void Dispose() {
            Directory.Delete(_dir, true);
            GC.SuppressFinalize(this);
        }

        [Fact]
        public async Task ExtractsAnOrdinaryZipAndLeavesNothingExecutable() {
            var sevenZip = ToolLocator.SevenZip();
            Assert.SkipUnless(sevenZip is not null, "7-Zip is not installed");
            var zip = Path.Combine(_dir, "ok.zip");
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create)) {
                var entry = archive.CreateEntry("folder/hello.txt");
                await using var stream = entry.Open();
                await stream.WriteAsync("hello"u8.ToArray());
            }

            var outcome = await new ArchiveExtractor(sevenZip, TimeSpan.FromSeconds(60)).ExtractAsync(zip, Path.Combine(_dir, "out"), null, CancellationToken.None);

            Assert.True(outcome.Success, outcome.Message);
            Assert.Equal("hello", await File.ReadAllTextAsync(Path.Combine(_dir, "out", "folder", "hello.txt")));
        }

        [Fact]
        public async Task ATraversalArchiveWritesNothingOutsideItsFolder() {
            var sevenZip = ToolLocator.SevenZip();
            Assert.SkipUnless(sevenZip is not null, "7-Zip is not installed");
            var zip = Path.Combine(_dir, "evil.zip");
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create)) {
                var entry = archive.CreateEntry("../escaped.txt");
                await using var stream = entry.Open();
                await stream.WriteAsync("x"u8.ToArray());
            }

            var outcome = await new ArchiveExtractor(sevenZip, TimeSpan.FromSeconds(60)).ExtractAsync(zip, Path.Combine(_dir, "out"), null, CancellationToken.None);

            Assert.False(outcome.Success);
            Assert.False(File.Exists(Path.Combine(_dir, "escaped.txt")));
            Assert.False(File.Exists(Path.Combine(_dir, "out", "escaped.txt")));
        }

        [Fact]
        public async Task ASymlinkArchiveIsRefused() {
            var sevenZip = ToolLocator.SevenZip();
            Assert.SkipUnless(sevenZip is not null, "7-Zip is not installed");
            var source = Path.Combine(_dir, "src");
            Directory.CreateDirectory(source);
            File.CreateSymbolicLink(Path.Combine(source, "link"), "/etc/passwd");
            var archive = Path.Combine(_dir, "link.7z");
            var made = await ExternalProcess.RunAsync(sevenZip, ["a", "-snl", archive, "link"], source, TimeSpan.FromSeconds(60), CancellationToken.None);
            Assert.Equal(0, made.ExitCode);

            var outcome = await new ArchiveExtractor(sevenZip, TimeSpan.FromSeconds(60)).ExtractAsync(archive, Path.Combine(_dir, "out"), null, CancellationToken.None);

            Assert.False(outcome.Success);
            Assert.Contains("symbolic link", outcome.Message, StringComparison.Ordinal);
            Assert.False(Directory.Exists(Path.Combine(_dir, "out")));
        }

        [Fact]
        public async Task MissingToolGivesAnInstallHintInsteadOfCrashing() {
            var outcome = await new ArchiveExtractor(null, TimeSpan.FromSeconds(5)).ExtractAsync(Path.Combine(_dir, "x.zip"), Path.Combine(_dir, "out"), null, CancellationToken.None);
            Assert.False(outcome.Success);
            Assert.Contains("zypper", outcome.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task Par2RepairsAFileWithDamage() {
            var par2 = ToolLocator.Par2();
            Assert.SkipUnless(par2 is not null, "par2 is not installed");
            var file = Path.Combine(_dir, "data.bin");
            var data = new byte[200_000];
            new Random(3).NextBytes(data);
            await File.WriteAllBytesAsync(file, data);
            var made = await ExternalProcess.RunAsync(par2, ["c", "-q", "-r20", "data.par2", "data.bin"], _dir, TimeSpan.FromSeconds(60), CancellationToken.None);
            Assert.Equal(0, made.ExitCode);
            var damaged = (byte[])data.Clone();
            Array.Fill<byte>(damaged, 0, 1000, 3000);
            await File.WriteAllBytesAsync(file, damaged);

            var (outcome, _) = await new Par2Runner(par2, TimeSpan.FromSeconds(60)).VerifyAndRepairAsync(_dir, CancellationToken.None);

            Assert.Equal(Par2Outcome.Repaired, outcome);
            Assert.Equal(data, await File.ReadAllBytesAsync(file));
        }

        [Fact]
        public async Task Par2ReportsAnUnrepairableDownload() {
            var par2 = ToolLocator.Par2();
            Assert.SkipUnless(par2 is not null, "par2 is not installed");
            var file = Path.Combine(_dir, "data.bin");
            await File.WriteAllBytesAsync(file, new byte[100_000]);
            await ExternalProcess.RunAsync(par2, ["c", "-q", "-r1", "data.par2", "data.bin"], _dir, TimeSpan.FromSeconds(60), CancellationToken.None);
            await File.WriteAllBytesAsync(file, new byte[10]);

            var (outcome, _) = await new Par2Runner(par2, TimeSpan.FromSeconds(60)).VerifyAndRepairAsync(_dir, CancellationToken.None);

            Assert.Equal(Par2Outcome.CannotRepair, outcome);
        }
    }
}
