using UsenetDesk.Downloads.Tools;

namespace UsenetDesk.Downloads.Tests {
    public class ToolsUnitTests {
        [Fact]
        public void ListingParserReadsEntriesFlagsAndSkipsTheHeader() {
            var entries = ArchiveListingParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "listing.txt")));
            Assert.Equal(4, entries.Count);
            Assert.True(entries[0].IsDirectory);
            Assert.False(entries[1].IsSymlink);
            Assert.Equal(3, entries[1].Size);
            Assert.True(entries[2].IsSymlink);
            Assert.True(entries[3].IsEncrypted);
        }

        [Theory]
        [InlineData("../evil.txt")]
        [InlineData("a/../../evil.txt")]
        [InlineData("/etc/cron.d/x")]
        [InlineData("C:/Windows/x")]
        [InlineData("..\\evil.txt")]
        public void TraversalIsRefused(string path) {
            var refusal = ArchiveRules.Refusal([new ArchiveEntry(path, 1, false, false, false)], 1, long.MaxValue);
            Assert.Contains("outside its folder", refusal, StringComparison.Ordinal);
        }

        [Fact]
        public void SymlinksAreRefused() {
            Assert.Contains("symbolic link", ArchiveRules.Refusal([new ArchiveEntry("l", 1, true, false, false)], 1, long.MaxValue), StringComparison.Ordinal);
        }

        [Fact]
        public void NotEnoughDiskSpaceIsRefusedBeforeWriting() {
            var refusal = ArchiveRules.Refusal([new ArchiveEntry("big", 10L * 1024 * 1024 * 1024, false, false, false)], 1000, 1024L * 1024 * 1024);
            Assert.Contains("free disk space", refusal, StringComparison.Ordinal);
        }

        [Fact]
        public void DecompressionBombsAreRefused() {
            var refusal = ArchiveRules.Refusal([new ArchiveEntry("zeros", 100L * 1024 * 1024 * 1024, false, false, false)], 10_000, long.MaxValue);
            Assert.Contains("decompression bomb", refusal, StringComparison.Ordinal);
        }

        [Fact]
        public void OrdinaryArchivesPass() {
            Assert.Null(ArchiveRules.Refusal([new ArchiveEntry("a/b.txt", 100, false, false, false)], 50, long.MaxValue));
        }

        [Fact]
        public void FinderPicksFirstVolumesOnly() {
            var dir = Path.Combine(Path.GetTempPath(), "dl-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try {
                foreach (var name in new[] { "a.part01.rar", "a.part02.rar", "b.rar", "b.r00", "c.7z", "d.7z.001", "d.7z.002", "e.txt", "f.zip" }) {
                    File.WriteAllText(Path.Combine(dir, name), "x");
                }

                Assert.Equal(["a.part01.rar", "b.rar", "c.7z", "d.7z.001", "f.zip"], ArchiveFinder.FirstVolumes(dir).Select(Path.GetFileName).Order(StringComparer.Ordinal));
            } finally {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public async Task ArgumentsAreNeverInterpretedByAShell() {
            var result = await ExternalProcess.RunAsync("/bin/echo", ["$(echo pwned); `id` | cat"], null, TimeSpan.FromSeconds(10), CancellationToken.None);
            Assert.Equal("$(echo pwned); `id` | cat", result.Output.Trim());
        }

        [Fact]
        public async Task SlowToolsAreStoppedAtTheTimeLimit() {
            var started = DateTimeOffset.UtcNow;
            var result = await ExternalProcess.RunAsync("/bin/sleep", ["30"], null, TimeSpan.FromMilliseconds(300), CancellationToken.None);
            Assert.True(result.TimedOut);
            Assert.True(DateTimeOffset.UtcNow - started < TimeSpan.FromSeconds(10));
        }

        [Fact]
        public async Task CancellationStopsTheTool() {
            using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ExternalProcess.RunAsync("/bin/sleep", ["30"], null, TimeSpan.FromSeconds(60), cts.Token));
        }

        [Fact]
        public void GuardRemovesSymlinksAndExecutableBits() {
            var dir = Path.Combine(Path.GetTempPath(), "dl-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try {
                var file = Path.Combine(dir, "run.sh");
                File.WriteAllText(file, "#!/bin/sh");
                File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                File.CreateSymbolicLink(Path.Combine(dir, "link"), "/etc/passwd");

                var files = ExtractionGuard.Secure(dir);

                Assert.Equal([file], files);
                Assert.False(File.Exists(Path.Combine(dir, "link")));
                Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(file));
            } finally {
                Directory.Delete(dir, true);
            }
        }
    }
}
