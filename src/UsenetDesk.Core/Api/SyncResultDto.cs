namespace UsenetDesk.Core.Api {
    /// <summary>What a sync did. Problems lists servers that failed, each in plain language, without stopping the others.</summary>
    public sealed record SyncResultDto(int NewArticles, int SkippedOld, IReadOnlyList<string> Problems);
}
