namespace UsenetDesk.Nntp.Errors {
    public sealed class NoSuchGroupException : NntpException {
        public NoSuchGroupException(string group)
            : base(411, $"This server does not carry the group {group}.") {
        }
    }
}
