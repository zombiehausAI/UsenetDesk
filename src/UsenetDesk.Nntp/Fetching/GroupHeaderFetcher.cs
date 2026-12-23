using System.Runtime.CompilerServices;
using UsenetDesk.Core.Articles;
using UsenetDesk.Nntp.Connections;

namespace UsenetDesk.Nntp.Fetching {
    /// <summary>
    /// Reads a group's headers in batches and applies the retention cutoff while reading, so articles older
    /// than the user's chosen period are never fetched or stored.
    /// </summary>
    public sealed class GroupHeaderFetcher {
        public const int DefaultBatchSize = 5000;

        private readonly NntpConnection _connection;
        private readonly int _batchSize;

        public GroupHeaderFetcher(NntpConnection connection, int batchSize = DefaultBatchSize) {
            ArgumentOutOfRangeException.ThrowIfLessThan(batchSize, 1);
            _connection = connection;
            _batchSize = batchSize;
        }

        /// <summary>
        /// Yields batches of headers newer than the cutoff. First sync (lastFetched below the server's low mark):
        /// newest first, stopping once a whole batch is older than the cutoff. Later syncs: only what is new, oldest first.
        /// </summary>
        public async IAsyncEnumerable<IReadOnlyList<ArticleHeader>> FetchAsync(string group, long lastFetched, DateTimeOffset cutoff, [EnumeratorCancellation] CancellationToken cancellationToken) {
            var info = await _connection.SelectGroupAsync(group, cancellationToken);
            if (info.High < info.Low || info.High == 0) {
                yield break;
            }

            if (lastFetched >= info.Low) {
                for (var from = lastFetched + 1; from <= info.High; from += _batchSize) {
                    var to = Math.Min(info.High, from + _batchSize - 1);
                    var recent = await ReadBatchAsync(from, to, cutoff, cancellationToken);
                    if (recent.Count > 0) {
                        yield return recent;
                    }
                }

                yield break;
            }

            for (var to = info.High; to >= info.Low; to -= _batchSize) {
                var from = Math.Max(info.Low, to - _batchSize + 1);
                var (headers, _) = await _connection.GetOverviewAsync(from, to, cancellationToken);
                var recent = headers.Where(header => header.Date >= cutoff).ToList();
                if (recent.Count > 0) {
                    yield return recent;
                }

                if (headers.Count > 0 && recent.Count == 0) {
                    yield break;
                }
            }
        }

        private async Task<IReadOnlyList<ArticleHeader>> ReadBatchAsync(long from, long to, DateTimeOffset cutoff, CancellationToken cancellationToken) {
            var (headers, _) = await _connection.GetOverviewAsync(from, to, cancellationToken);
            return headers.Where(header => header.Date >= cutoff).ToList();
        }
    }
}
