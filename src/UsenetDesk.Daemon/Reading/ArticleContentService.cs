using UsenetDesk.Core.Api;
using UsenetDesk.Daemon.Servers;
using UsenetDesk.Data.Queries;
using UsenetDesk.Nntp.Pooling;

namespace UsenetDesk.Daemon.Reading {
    /// <summary>Fetches one article from the best server and prepares it for display.</summary>
    public sealed class ArticleContentService {
        private readonly ArticleQueries _queries;
        private readonly ServerPoolRegistry _registry;

        public ArticleContentService(ArticleQueries queries, ServerPoolRegistry registry) {
            _queries = queries;
            _registry = registry;
        }

        public async Task<ArticleContentDto> GetAsync(Guid articleId, CancellationToken cancellationToken) {
            var summary = await _queries.FindAsync(articleId, cancellationToken)
                ?? throw new KeyNotFoundException("That message is no longer stored. It may have expired; refresh the group.");
            var fetcher = await _registry.GetFetcherAsync(cancellationToken);
            var fetched = await fetcher.FetchArticleAsync(summary.MessageId, ConnectionPurpose.Read, cancellationToken);
            return await MessageParser.ParseAsync(summary.Id, summary.MessageId, summary.Date, fetched.Data, cancellationToken);
        }
    }
}
