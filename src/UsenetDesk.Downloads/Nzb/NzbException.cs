namespace UsenetDesk.Downloads.Nzb {
    /// <summary>The NZB cannot be used. The message says why, in words for the user.</summary>
    public sealed class NzbException : Exception {
        public NzbException(string message)
            : base(message) {
        }
    }
}
