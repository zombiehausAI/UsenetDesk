namespace UsenetDesk.Core.Api {
    public sealed record PostResultDto(string MessageId, Guid ServerId, string ServerName, bool AlreadyThere);
}
