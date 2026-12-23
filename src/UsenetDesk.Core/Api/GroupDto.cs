using UsenetDesk.Core.Groups;
using UsenetDesk.Core.Retention;

namespace UsenetDesk.Core.Api {
    public sealed record GroupDto(Guid Id, string Name, string Description, bool Subscribed, GroupSection Section, int Unread, RetentionPeriod? Retention, PostingStatus PostingStatus);
}
