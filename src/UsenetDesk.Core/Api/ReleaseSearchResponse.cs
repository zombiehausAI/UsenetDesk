using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Core.Api {
    /// <summary>Merged results, and for each indexer that failed, why. A failure never hides the other indexers' results.</summary>
    public sealed record ReleaseSearchResponse(IReadOnlyList<SearchResult> Results, IReadOnlyDictionary<string, string> Failures);
}
