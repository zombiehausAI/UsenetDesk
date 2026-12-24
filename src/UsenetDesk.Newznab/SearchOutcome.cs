using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Newznab {
    /// <summary>The merged results plus, per indexer that failed, why. One broken indexer never hides the others' results.</summary>
    public sealed record SearchOutcome(IReadOnlyList<SearchResult> Results, IReadOnlyDictionary<string, string> Failures);
}
