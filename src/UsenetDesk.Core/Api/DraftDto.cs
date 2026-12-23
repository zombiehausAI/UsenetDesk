using UsenetDesk.Core.Posting;

namespace UsenetDesk.Core.Api {
    public sealed record DraftDto(Guid Id, DraftKind Kind, string Newsgroups, string Subject, string References, string Body, Guid? IdentityId, Guid? ServerId, string MessageId, string LastError, DateTimeOffset UpdatedAt);
}
