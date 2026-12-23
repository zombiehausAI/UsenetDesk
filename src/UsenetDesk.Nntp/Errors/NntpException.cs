namespace UsenetDesk.Nntp.Errors {
    /// <summary>The server answered with a code we did not expect. The message is written for the user.</summary>
    public class NntpException : Exception {
        public NntpException(int code, string message)
            : base(message) {
            Code = code;
        }

        public NntpException(string message)
            : base(message) {
        }

        public NntpException(string message, Exception inner)
            : base(message, inner) {
        }

        /// <summary>The NNTP response code, or 0 when the failure was not a server answer.</summary>
        public int Code { get; }
    }
}
