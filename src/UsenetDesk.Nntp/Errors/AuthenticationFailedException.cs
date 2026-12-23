namespace UsenetDesk.Nntp.Errors {
    public sealed class AuthenticationFailedException : NntpException {
        public AuthenticationFailedException(int code, string serverText)
            : base(code, $"The server refused the username or password ({code} {serverText}). Check them in the server settings.") {
        }
    }
}
