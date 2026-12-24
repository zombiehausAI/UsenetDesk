namespace UsenetDesk.Core.Indexers {
    /// <summary>A failure written for the user: what happened and what to do. Never contains the API key.</summary>
    public sealed class IndexerException : Exception {
        public IndexerException(string message)
            : base(message) {
        }

        public IndexerException(string message, Exception inner)
            : base(message, inner) {
        }
    }
}
