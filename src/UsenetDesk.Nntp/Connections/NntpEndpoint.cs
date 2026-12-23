namespace UsenetDesk.Nntp.Connections {
    /// <summary>Everything needed to open and sign in to one server connection. The password is plain text here, in memory only.</summary>
    public sealed record NntpEndpoint(string Host, int Port, bool UseTls, string Username, string Password) {
        public override string ToString() {
            return $"{Host}:{Port}";
        }
    }
}
