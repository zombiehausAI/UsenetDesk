namespace UsenetDesk.Core.Api {
    /// <summary>ApiKey null keeps the saved key on update; empty text removes it.</summary>
    public sealed record IndexerInput(string Name, string BaseUrl, string? ApiKey, bool Enabled, int Priority, int MinSecondsBetweenRequests);
}
