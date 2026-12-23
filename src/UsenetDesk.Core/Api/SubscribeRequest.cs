using UsenetDesk.Core.Groups;

namespace UsenetDesk.Core.Api {
    public sealed record SubscribeRequest(string Name, GroupSection Section);
}
