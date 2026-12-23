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

        public const long MaxAttachmentBytes = 50L * 1024 * 1024;

        public async Task<AttachmentData> GetAttachmentAsync(Guid articleId, int index, CancellationToken cancellationToken) {
            var summary = await _queries.FindAsync(articleId, cancellationToken)
                ?? throw new KeyNotFoundException("That message is no longer stored. It may have expired; refresh the group.");
            var fetcher = await _registry.GetFetcherAsync(cancellationToken);
            var fetched = await fetcher.FetchArticleAsync(summary.MessageId, ConnectionPurpose.Read, cancellationToken);
            var attachment = await MessageParser.ExtractAttachmentAsync(fetched.Data, index, cancellationToken);
            if (attachment.Data.Length > MaxAttachmentBytes) {
                throw new InvalidOperationException("This attachment is larger than 50 MB, which is more than UsenetDesk will open from a text group.");
            }

            return attachment;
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
