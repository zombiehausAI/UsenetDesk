using System.Text;
using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Newznab {
    /// <summary>
    /// The same release is often on several indexers. Results are the same release when title, size, poster and posting day match;
    /// the one from the indexer listed first (lowest priority number) is kept. Matching by segment IDs needs the NZB, so it happens at download time.
    /// </summary>
    public static class ResultDeduplicator {
        public static IReadOnlyList<SearchResult> Merge(IEnumerable<SearchResult> ordered) {
            var seen = new HashSet<string>();
            var kept = new List<SearchResult>();
            foreach (var result in ordered) {
                if (seen.Add(Key(result))) {
                    kept.Add(result);
                }
            }

            return kept;
        }

        private static string Key(SearchResult r) {
            var title = new StringBuilder();
            foreach (var c in r.Title) {
                if (char.IsLetterOrDigit(c)) {
                    title.Append(char.ToLowerInvariant(c));
                }
            }

            return $"{title}|{r.Size}|{r.Poster.ToLowerInvariant()}|{r.PostedAt.UtcDateTime:yyyyMMdd}";
        }
    }
}
