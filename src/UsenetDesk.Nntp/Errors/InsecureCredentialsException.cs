namespace UsenetDesk.Nntp.Errors {
    /// <summary>Signing in was refused locally because it would send the password without encryption.</summary>
    public sealed class InsecureCredentialsException : NntpException {
        public InsecureCredentialsException()
            : base("This server is set up without encryption, so UsenetDesk will not send your password. Turn on TLS for the server (usually port 563).") {
        }
    }
}
