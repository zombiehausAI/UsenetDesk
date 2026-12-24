namespace UsenetDesk.UI.State {
    /// <summary>What went wrong, in words for the user, and whether the daemon itself is unreachable.</summary>
    public sealed record Failure(string Message, bool IsOffline);
}
