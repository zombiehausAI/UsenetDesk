namespace UsenetDesk.Core.Api {
    public enum PostSeverity {
        /// <summary>Worth knowing; sending is still allowed.</summary>
        Warning = 0,
        /// <summary>Sending is blocked until this is fixed.</summary>
        Error = 1,
    }
}
