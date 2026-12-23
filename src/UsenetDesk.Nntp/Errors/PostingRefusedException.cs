namespace UsenetDesk.Nntp.Errors {
    /// <summary>440 (posting not permitted) or 441 (posting failed). ServerText is the server's own reason.</summary>
    public sealed class PostingRefusedException : NntpException {
        public PostingRefusedException(int code, string serverText)
            : base(code, code == 440
                ? $"This server does not allow posting on your account ({code} {serverText})."
                : $"The server rejected the post ({code} {serverText}). Your draft is kept.") {
            ServerText = serverText;
        }

        public string ServerText { get; }
    }
}
