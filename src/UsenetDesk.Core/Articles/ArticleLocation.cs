using UsenetDesk.Core.Groups;

namespace UsenetDesk.Core.Articles {
    /// <summary>Where one server keeps an article: its number in that server's copy of one group (so crossposts and multiple servers all work).</summary>
    public sealed class ArticleLocation {
        public Guid Id { get; set; } = Guid.CreateVersion7();

        public Guid ArticleId { get; set; }

        public Article? Article { get; set; }

        public Guid ServerGroupId { get; set; }

        public ServerGroup? ServerGroup { get; set; }

        public long ArticleNumber { get; set; }
    }
}
