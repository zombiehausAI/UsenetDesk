namespace UsenetDesk.Core.Articles {
    /// <summary>One line of a server's overview (OVER/XOVER), parsed. Number is that server's article number.</summary>
    public sealed record ArticleHeader(long Number, string MessageId, string Subject, string From, DateTimeOffset Date, string References, long Bytes, int Lines);
}
