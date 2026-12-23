namespace UsenetDesk.Core.Api {
    /// <summary>One node of a thread tree. ArticleId is null for a placeholder (a missing parent).</summary>
    public sealed record ThreadDto(Guid? ArticleId, string Subject, string From, DateTimeOffset Date, bool IsRead, int Count, IReadOnlyList<ThreadDto> Children);
}
