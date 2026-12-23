namespace UsenetDesk.Nntp.Errors {
    /// <summary>430 (or 423/420): this server does not have the article.</summary>
    public sealed class ArticleNotFoundException : NntpException {
        public ArticleNotFoundException(int code, string serverText)
            : base(code, $"The server does not have this article ({code} {serverText}).") {
        }
    }
}
