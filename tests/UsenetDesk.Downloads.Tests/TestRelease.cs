using UsenetDesk.Downloads.Nzb;
using UsenetDesk.TestSupport;

namespace UsenetDesk.Downloads.Tests {
    /// <summary>Builds an NZB and the matching yEnc articles for a set of files, so a fake news server can serve a whole release.</summary>
    internal sealed class TestRelease {
        public List<NzbFile> Files { get; } = [];

        public List<FakeArticle> Articles { get; } = [];

        public NzbDocument Nzb => new(new Dictionary<string, string>(), Files);

        public void Add(string name, byte[] data, int segmentSize, params int[] withheldSegments) {
            var segments = new List<NzbSegment>();
            var parts = (data.Length + segmentSize - 1) / segmentSize;
            for (var part = 1; part <= parts; part++) {
                var begin = (part - 1) * segmentSize;
                var chunk = data[begin..Math.Min(data.Length, begin + segmentSize)];
                var id = $"{Guid.NewGuid():N}@test.invalid";
                segments.Add(new NzbSegment(part, chunk.Length, id));
                if (!withheldSegments.Contains(part)) {
                    var body = YencEncoder.Encode(chunk, name, data.Length, part, parts, begin);
                    Articles.Add(new FakeArticle(Articles.Count + 1, $"<{id}>", "s", "f", "Tue, 22 Dec 2026 10:00:00 +0000", string.Empty, string.Empty) { RawBody = body });
                }
            }

            Files.Add(new NzbFile($"\"{name}\" yEnc (1/{parts})", "poster", DateTimeOffset.UnixEpoch, ["alt.binaries.test"], segments));
        }
    }
}
