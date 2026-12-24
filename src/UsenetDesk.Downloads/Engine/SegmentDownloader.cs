using UsenetDesk.Downloads.Files;
using UsenetDesk.Downloads.Nzb;
using UsenetDesk.Downloads.Yenc;
using UsenetDesk.Nntp.Errors;
using UsenetDesk.Nntp.Fetching;
using UsenetDesk.Nntp.Pooling;

namespace UsenetDesk.Downloads.Engine {
    /// <summary>The download phase: fetch every segment in parallel, store it, and assemble each file as soon as its last segment is in.</summary>
    public sealed class SegmentDownloader {
        private const int Attempts = 2;
        private readonly ArticleFetcher _fetcher;
        private readonly int _concurrency;

        public SegmentDownloader(ArticleFetcher fetcher, int concurrency) {
            _fetcher = fetcher;
            _concurrency = Math.Max(1, concurrency);
        }

        public async Task<(IReadOnlyList<AssembledFile> Files, int FailedSegments)> RunAsync(
            NzbDocument nzb, SegmentStore store, string filesDirectory, Action<long, int> onSegment, CancellationToken cancellationToken) {
            Directory.CreateDirectory(filesDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var remaining = nzb.Files.Select(file => file.Segments.Count).ToArray();
            var assembled = new AssembledFile?[nzb.Files.Count];
            var failed = 0;
            var work = nzb.Files.SelectMany((file, index) => file.Segments.Select(segment => (File: index, Segment: segment))).ToList();
            await Parallel.ForEachAsync(work, new ParallelOptions { MaxDegreeOfParallelism = _concurrency, CancellationToken = cancellationToken }, async (item, token) => {
                var ok = store.Has(item.File, item.Segment.Number) || await FetchAsync(store, item.File, item.Segment, token);
                if (!ok) {
                    onSegment(item.Segment.Bytes, Interlocked.Increment(ref failed));
                } else {
                    onSegment(item.Segment.Bytes, Volatile.Read(ref failed));
                }

                if (Interlocked.Decrement(ref remaining[item.File]) == 0) {
                    assembled[item.File] = await FileAssembler.AssembleAsync(store, item.File, nzb.Files[item.File], filesDirectory, token);
                }
            });
            return (assembled.OfType<AssembledFile>().ToList(), failed);
        }

        private async Task<bool> FetchAsync(SegmentStore store, int fileIndex, NzbSegment segment, CancellationToken cancellationToken) {
            for (var attempt = 0; attempt < Attempts; attempt++) {
                try {
                    var article = await _fetcher.FetchBodyAsync($"<{segment.MessageId}>", ConnectionPurpose.Download, cancellationToken);
                    await store.SaveAsync(fileIndex, segment.Number, YencDecoder.Decode(article.Data), cancellationToken);
                    return true;
                } catch (ArticleUnavailableException) {
                    return false;
                } catch (YencException) {
                    // Damaged in transit: one more try, then leave the gap for PAR2.
                }
            }

            return false;
        }
    }
}
