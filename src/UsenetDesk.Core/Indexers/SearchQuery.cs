namespace UsenetDesk.Core.Indexers {
    /// <summary>What to look for. Fields that do not apply to the kind of search are ignored.</summary>
    public sealed record SearchQuery(
        string Text,
        SearchKind Kind = SearchKind.General,
        IReadOnlyList<int>? Categories = null,
        int? Season = null,
        int? Episode = null,
        string? ImdbId = null,
        string? TvdbId = null,
        int Limit = 100);
}
