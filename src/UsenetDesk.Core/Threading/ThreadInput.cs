namespace UsenetDesk.Core.Threading {
    /// <summary>What the threader needs to know about one message. Key identifies it to the caller (for example the article id).</summary>
    public sealed record ThreadInput(Guid Key, string MessageId, IReadOnlyList<string> References, string Subject, DateTimeOffset Date);
}
