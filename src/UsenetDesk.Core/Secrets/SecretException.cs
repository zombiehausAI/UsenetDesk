namespace UsenetDesk.Core.Secrets {
    /// <summary>A secret could not be protected or unprotected. The message says what to do next and never contains the secret.</summary>
    public sealed class SecretException : Exception {
        public SecretException(string message)
            : base(message) {
        }

        public SecretException(string message, Exception inner)
            : base(message, inner) {
        }
    }
}
