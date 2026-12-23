namespace UsenetDesk.Core.Articles {
    /// <summary>An article as the reader lists it.</summary>
    public sealed record ArticleSummary(Guid Id, string MessageId, string Subject, string From, DateTimeOffset Date, string References, long Bytes, bool IsRead);
}
