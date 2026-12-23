namespace UsenetDesk.Nntp.Fetching {
    public sealed record FetchedArticle(Guid ServerId, byte[] Data);
}
