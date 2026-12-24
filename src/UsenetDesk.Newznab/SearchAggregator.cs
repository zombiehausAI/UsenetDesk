using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Newznab {
    public static class SearchAggregator {
        /// <summary>Asks every provider at once. Providers are given in priority order, which decides which duplicate is kept.</summary>
        public static async Task<SearchOutcome> SearchAsync(IReadOnlyList<ISearchProvider> providers, SearchQuery query, CancellationToken cancellationToken) {
            var tasks = providers.Select(provider => AskAsync(provider, query, cancellationToken)).ToList();
            var answers = await Task.WhenAll(tasks);
            var failures = new Dictionary<string, string>();
            var all = new List<SearchResult>();
            foreach (var (provider, results, error) in answers) {
                if (error is not null) {
                    failures[provider.Name] = error;
                } else {
                    all.AddRange(results);
                }
            }

            return new SearchOutcome(ResultDeduplicator.Merge(all), failures);
        }

        private static async Task<(ISearchProvider Provider, IReadOnlyList<SearchResult> Results, string? Error)> AskAsync(ISearchProvider provider, SearchQuery query, CancellationToken cancellationToken) {
            try {
                return (provider, await provider.SearchAsync(query, cancellationToken), null);
            } catch (IndexerException ex) {
                return (provider, [], ex.Message);
            }
        }

        /// <summary>Gets the NZB from the indexer that listed the result; if that fails, says so rather than silently using another.</summary>
        public static Task<byte[]> GetNzbAsync(IReadOnlyList<ISearchProvider> providers, SearchResult result, CancellationToken cancellationToken) {
            var provider = providers.FirstOrDefault(p => p.Id == result.IndexerId)
                ?? throw new IndexerException($"{result.IndexerName} is no longer set up, or is switched off.");
            return provider.GetNzbAsync(result.ResultId, cancellationToken);
        }
    }
}
