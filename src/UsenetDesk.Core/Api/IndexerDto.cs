namespace UsenetDesk.Core.Api {
    public sealed record IndexerDto(Guid Id, string Name, string BaseUrl, bool HasApiKey, bool Enabled, int Priority, int MinSecondsBetweenRequests);
}
