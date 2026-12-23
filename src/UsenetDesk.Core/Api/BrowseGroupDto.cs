using UsenetDesk.Core.Groups;

namespace UsenetDesk.Core.Api {
    /// <summary>A group found on a server while browsing.</summary>
    public sealed record BrowseGroupDto(string Name, long ArticleCount, PostingStatus Status, bool Subscribed);
}
