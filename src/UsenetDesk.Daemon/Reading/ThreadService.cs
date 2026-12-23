using UsenetDesk.Core.Api;
using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Text;
using UsenetDesk.Core.Threading;
using UsenetDesk.Data.Queries;

namespace UsenetDesk.Daemon.Reading {
    /// <summary>Builds the thread list for a group: newest threads first, replies nested under their parents.</summary>
    public sealed class ThreadService {
        private readonly ArticleQueries _queries;

        public ThreadService(ArticleQueries queries) {
            _queries = queries;
        }

        public async Task<IReadOnlyList<ThreadDto>> GetThreadsAsync(Guid groupId, int limit, CancellationToken cancellationToken) {
            var articles = await _queries.GetGroupArticlesAsync(groupId, limit, cancellationToken);
            var byId = articles.ToDictionary(article => article.Id);
            var inputs = articles.Select(article => new ThreadInput(
                article.Id,
                article.MessageId,
                article.References.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                article.Subject,
                article.Date));

            return JwzThreader.Build(inputs).Select(node => ToDto(node, byId)).ToList();
        }

        private static ThreadDto ToDto(ThreadNode node, Dictionary<Guid, ArticleSummary> byId) {
            var children = node.Children.Select(child => ToDto(child, byId)).ToList();
            if (node.Message is null) {
                var first = children.FirstOrDefault();
                return new ThreadDto(null, first?.Subject ?? string.Empty, string.Empty, node.LatestDate, true, node.Count, children);
            }

            var article = byId[node.Message.Key];
            return new ThreadDto(article.Id, TextSanitizer.ForSingleLine(article.Subject), TextSanitizer.ForSingleLine(article.From), article.Date, article.IsRead, node.Count, children);
        }
    }
}
