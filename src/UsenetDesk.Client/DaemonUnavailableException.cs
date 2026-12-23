namespace UsenetDesk.Client {
    /// <summary>The daemon cannot be reached. The message says what happened and what to do next.</summary>
    public sealed class DaemonUnavailableException : Exception {
        public DaemonUnavailableException(string message)
            : base(message) {
        }

        public DaemonUnavailableException(string message, Exception inner)
            : base(message, inner) {
        }
    }
}
