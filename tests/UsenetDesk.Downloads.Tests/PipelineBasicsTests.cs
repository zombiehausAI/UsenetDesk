using UsenetDesk.Downloads.Files;
using UsenetDesk.Downloads.Nzb;
using UsenetDesk.Downloads.Yenc;
using UsenetDesk.TestSupport;

namespace UsenetDesk.Downloads.Tests {
    public class PipelineBasicsTests {
        private static byte[] Fixture(string name) {
            return File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
        }

        [Fact]
        public void DecodesASingleFixture() {
            var part = YencDecoder.Decode(Fixture("single.yenc"));
            Assert.Equal("hello file.txt", part.Name);
            Assert.Equal("hello"u8.ToArray(), part.Data);
        }

        [Fact]
        public void DecodesRandomDataIncludingEscapedBytes() {
            var data = new byte[5000];
            new Random(7).NextBytes(data);
            var part = YencDecoder.Decode(YencEncoder.Encode(data, "x.bin"));
            Assert.Equal(data, part.Data);
        }

        [Fact]
        public void DecodesMultipartFixturesWithPositions() {
            var first = YencDecoder.Decode(Fixture("part1.yenc"));
            var second = YencDecoder.Decode(Fixture("part2.yenc"));
            Assert.Equal((0L, 10L, 2), (first.Begin, first.TotalSize, first.TotalParts));
            Assert.Equal(6L, second.Begin);
            Assert.Equal("ABCDEFGHIJ", System.Text.Encoding.ASCII.GetString([.. first.Data, .. second.Data]));
        }

        [Fact]
        public void RejectsBadChecksumTruncationAndNonYenc() {
            var data = new byte[300];
            Assert.Throws<YencException>(() => YencDecoder.Decode(YencEncoder.Encode(data, "x", corruptCrc: true)));
            var good = YencEncoder.Encode(data, "x");
            Assert.Throws<YencException>(() => YencDecoder.Decode(good[..(good.Length / 2)]));
            Assert.Throws<YencException>(() => YencDecoder.Decode("just some text\r\n"u8.ToArray()));
        }

        [Fact]
        public void RejectsPartsThatDoNotFitTheFile() {
            var article = YencEncoder.Encode(new byte[100], "x", totalSize: 50, part: 1, totalParts: 1);
            Assert.Throws<YencException>(() => YencDecoder.Decode(article));
        }

        [Fact]
        public void Crc32MatchesTheKnownValue() {
            Assert.Equal(0xCBF43926u, Crc32.Compute("123456789"u8));
        }

        [Fact]
        public void NzbParsesEvenWithADoctypeAndSkipsBadSegments() {
            var nzb = NzbParser.Parse(Fixture("sample.nzb"));
            Assert.Equal("Some Release", nzb.Meta["title"]);
            var file = Assert.Single(nzb.Files);
            Assert.Equal(["seg1@example.invalid", "seg2@example.invalid"], file.Segments.Select(s => s.MessageId));
            Assert.Equal(200, nzb.TotalBytes);
            Assert.Equal(new DateTimeOffset(2026, 3, 3, 9, 40, 0, TimeSpan.Zero), file.Date);
        }

        [Fact]
        public void NzbRejectsGarbageAndEmptyFilesWithReadableMessages() {
            Assert.Contains("not a valid NZB", Assert.Throws<NzbException>(() => NzbParser.Parse("<html><body>"u8.ToArray())).Message, StringComparison.Ordinal);
            Assert.Contains("not an NZB", Assert.Throws<NzbException>(() => NzbParser.Parse("<rss/>"u8.ToArray())).Message, StringComparison.Ordinal);
            Assert.Contains("no downloadable", Assert.Throws<NzbException>(() => NzbParser.Parse("<nzb xmlns=\"x\"/>"u8.ToArray())).Message, StringComparison.Ordinal);
        }

        [Fact]
        public void NzbDoesNotResolveExternalEntities() {
            var xml = "<?xml version=\"1.0\"?><!DOCTYPE nzb [<!ENTITY e SYSTEM \"file:///etc/passwd\">]><nzb><file subject=\"&e;\"><segments><segment bytes=\"1\" number=\"1\">a@b</segment></segments></file></nzb>";
            // The entity is never fetched; the file is simply refused.
            Assert.Throws<NzbException>(() => NzbParser.Parse(System.Text.Encoding.UTF8.GetBytes(xml)));
        }

        [Theory]
        [InlineData("[1/9] - \"My File.part01.rar\" yEnc (1/50)", "My File.part01.rar")]
        [InlineData("Some.Release.Name.mkv yEnc (1/20)", "Some.Release.Name.mkv")]
        [InlineData("\"../../etc/passwd\" yEnc (1/1)", "passwd")]
        public void SubjectsYieldSafeNames(string subject, string expected) {
            Assert.Equal(expected, SubjectParser.FileName(subject));
        }

        [Theory]
        [InlineData("../../x", "x")]
        [InlineData("a/b\\c.txt", "c.txt")]
        [InlineData("con:fig?.txt", "config.txt")]
        [InlineData("   ...   ", "file")]
        [InlineData("evil\u202egnp.exe", "eviLgnp.exe")]
        public void FileNamesAreCleaned(string input, string expected) {
            var result = SafeFileName.Clean(input);
            if (input.Contains('\u202e', StringComparison.Ordinal)) {
                Assert.DoesNotContain('\u202e', result);
            } else {
                Assert.Equal(expected, result);
            }
        }

        [Fact]
        public async Task SegmentsAssembleInPlaceAndGapsAreCounted() {
            var root = Path.Combine(Path.GetTempPath(), "dl-" + Guid.NewGuid().ToString("N"));
            try {
                var store = new SegmentStore(Path.Combine(root, "seg"));
                var done = Path.Combine(root, "done");
                Directory.CreateDirectory(done);
                var nzb = new NzbFile("\"multi.bin\" yEnc (1/3)", "p", DateTimeOffset.UnixEpoch, [], [new NzbSegment(1, 6, "a@b"), new NzbSegment(2, 4, "c@d"), new NzbSegment(3, 1, "e@f")]);
                await store.SaveAsync(0, 1, YencDecoder.Decode(Fixture("part1.yenc")), CancellationToken.None);
                await store.SaveAsync(0, 2, YencDecoder.Decode(Fixture("part2.yenc")), CancellationToken.None);

                var file = await FileAssembler.AssembleAsync(store, 0, nzb, done, CancellationToken.None);

                Assert.Equal("multi.bin", file.Name);
                Assert.Equal(1, file.MissingSegments);
                Assert.Equal("ABCDEFGHIJ", await File.ReadAllTextAsync(file.Path));
                Assert.Empty(Directory.GetFiles(Path.Combine(root, "seg")));
                Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(file.Path));
            } finally {
                Directory.Delete(root, true);
            }
        }

        [Fact]
        public void UniquePathNeverOverwrites() {
            var dir = Path.Combine(Path.GetTempPath(), "dl-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try {
                File.WriteAllText(Path.Combine(dir, "a.txt"), "x");
                Assert.Equal(Path.Combine(dir, "a (2).txt"), SafeFileName.UniquePath(dir, "a.txt"));
            } finally {
                Directory.Delete(dir, true);
            }
        }
    }
}
