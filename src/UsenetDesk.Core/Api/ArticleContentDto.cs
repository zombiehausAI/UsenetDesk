namespace UsenetDesk.Core.Api {
    /// <summary>An article ready to display: decoded text only, never HTML. Attachments are listed, not inlined.</summary>
    public sealed record ArticleContentDto(
        Guid Id,
        string MessageId,
        string Subject,
        string From,
        DateTimeOffset Date,
        string Newsgroups,
        string References,
        string Body,
        IReadOnlyList<AttachmentDto> Attachments,
        string HeaderText);
}
