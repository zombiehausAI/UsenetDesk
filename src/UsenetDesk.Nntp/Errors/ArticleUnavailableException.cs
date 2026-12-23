namespace UsenetDesk.Nntp.Errors {
    /// <summary>No configured server could supply the article. The message lists what was tried.</summary>
    public sealed class ArticleUnavailableException : NntpException {
        public ArticleUnavailableException(string message)
            : base(message) {
        }
    }
}
