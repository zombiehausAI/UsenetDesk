using UsenetDesk.Nntp.Errors;
using UsenetDesk.Nntp.Pooling;

namespace UsenetDesk.Nntp.Fetching {
    /// <summary>
    /// Gets an article from the best server that has it: lowest priority number first, falling back on 430 or
    /// connection trouble, and trying "fill only" (block account) servers last.
    /// </summary>
    public sealed class ArticleFetcher {
        private readonly List<ServerPool> _servers;

        public ArticleFetcher(IEnumerable<ServerPool> servers) {
            _servers = servers.OrderBy(server => server.FillOnly).ThenBy(server => server.Priority).ToList();
        }

        public Task<FetchedArticle> FetchBodyAsync(string messageId, ConnectionPurpose purpose, CancellationToken cancellationToken) {
            return FetchAsync((connection, token) => connection.GetBodyAsync(messageId, token), purpose, cancellationToken);
        }

        public Task<FetchedArticle> FetchArticleAsync(string messageId, ConnectionPurpose purpose, CancellationToken cancellationToken) {
            return FetchAsync((connection, token) => connection.GetArticleAsync(messageId, token), purpose, cancellationToken);
        }

        private async Task<FetchedArticle> FetchAsync(Func<Connections.NntpConnection, CancellationToken, Task<byte[]>> get, ConnectionPurpose purpose, CancellationToken cancellationToken) {
            if (_servers.Count == 0) {
                throw new ArticleUnavailableException("No news server is set up. Add one in Settings.");
            }

            var notes = new List<string>();
            foreach (var server in _servers) {
                try {
                    await using var lease = await server.Pool.LeaseAsync(purpose, cancellationToken);
                    return new FetchedArticle(server.ServerId, await get(lease.Connection, cancellationToken));
                } catch (ArticleNotFoundException) {
                    notes.Add($"{server.Name}: does not have it");
                } catch (NntpException ex) {
                    notes.Add($"{server.Name}: {ex.Message}");
                }
            }

            throw new ArticleUnavailableException("No server could supply this article. " + string.Join("; ", notes) + ".");
        }
    }
}
