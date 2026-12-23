namespace UsenetDesk.Nntp.Pooling {
    public enum ConnectionPurpose {
        /// <summary>Reading headers and articles for the reader, and posting. May use every connection.</summary>
        Read = 0,
        /// <summary>Bulk downloading. Limited so some connections stay free for reading.</summary>
        Download = 1,
    }
}
