using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Posting;
using UsenetDesk.Core.Servers;
using UsenetDesk.Daemon.Servers;
using UsenetDesk.Data;
using UsenetDesk.Nntp.Errors;
using UsenetDesk.Nntp.Pooling;

namespace UsenetDesk.Daemon.Posting {
    /// <summary>Previews and sends drafts. The same code serves every front end, so headers, quoting and checks never differ.</summary>
    public sealed class PostingService {
        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;
        private readonly DraftService _drafts;
        private readonly IdentityService _identities;
        private readonly PostingServerChooser _chooser;
        private readonly ServerPoolRegistry _registry;
        private readonly TimeProvider _time;

        public PostingService(IDbContextFactory<UsenetDeskDbContext> factory, DraftService drafts, IdentityService identities, PostingServerChooser chooser, ServerPoolRegistry registry, TimeProvider time) {
            _factory = factory;
            _drafts = drafts;
            _identities = identities;
            _chooser = chooser;
            _registry = registry;
            _time = time;
        }

        public async Task<PostPreviewDto> PreviewAsync(Guid draftId, Guid? serverId, CancellationToken cancellationToken) {
            var draft = await _drafts.LoadAsync(draftId, cancellationToken);
            var identity = await _identities.ResolveAsync(draft.IdentityId, cancellationToken);
            var server = await _chooser.ChooseAsync(serverId ?? draft.ServerId, draft.Newsgroups, cancellationToken);
            var checks = await RunChecksAsync(draft, identity, server, cancellationToken);
            var canSend = identity is not null && server is not null && checks.All(check => check.Severity != PostSeverity.Error);
            var text = identity is null ? string.Empty : ArticleComposer.Compose(draft, identity, _time.GetUtcNow());
            return new PostPreviewDto(text, server?.Id, server?.Name ?? string.Empty, checks, canSend);
        }

        public async Task<PostResultDto> SendAsync(Guid draftId, Guid? serverId, CancellationToken cancellationToken) {
            var draft = await _drafts.LoadAsync(draftId, cancellationToken);
            var identity = await _identities.ResolveAsync(draft.IdentityId, cancellationToken);
            var server = await _chooser.ChooseAsync(serverId ?? draft.ServerId, draft.Newsgroups, cancellationToken);
            var checks = await RunChecksAsync(draft, identity, server, cancellationToken);
            var errors = checks.Where(check => check.Severity == PostSeverity.Error).Select(check => check.Message).ToList();
            if (errors.Count > 0 || identity is null || server is null) {
                throw new InvalidOperationException(string.Join(' ', errors));
            }

            var pool = (await _registry.GetPoolsAsync(cancellationToken)).FirstOrDefault(candidate => candidate.ServerId == server.Id)
                ?? throw new InvalidOperationException($"{server.Name} is not available. Check that it is switched on.");

            try {
                await using var lease = await pool.Pool.LeaseAsync(ConnectionPurpose.Read, cancellationToken);
                if (!string.IsNullOrEmpty(draft.LastError) && await lease.Connection.ExistsAsync(draft.MessageId, cancellationToken)) {
                    await _drafts.DeleteAsync(draft.Id, cancellationToken);
                    return new PostResultDto(draft.MessageId, server.Id, server.Name, AlreadyThere: true);
                }

                await lease.Connection.PostAsync(ArticleComposer.Compose(draft, identity, _time.GetUtcNow()), cancellationToken);
            } catch (PostingRefusedException ex) {
                await _drafts.RecordFailureAsync(draft.Id, ex.Message, cancellationToken);
                await RecordRefusalAsync(server.Id, ex.Message, cancellationToken);
                throw;
            } catch (NntpException ex) {
                await _drafts.RecordFailureAsync(draft.Id, ex.Message, cancellationToken);
                throw;
            }

            await _drafts.DeleteAsync(draft.Id, cancellationToken);
            return new PostResultDto(draft.MessageId, server.Id, server.Name, AlreadyThere: false);
        }

        private async Task<IReadOnlyList<PostCheckDto>> RunChecksAsync(Draft draft, Identity? identity, Server? server, CancellationToken cancellationToken) {
            if (server is null || !server.Enabled) {
                return await PostChecker.CheckAsync(draft, identity, server, null, cancellationToken);
            }

            var pool = (await _registry.GetPoolsAsync(cancellationToken)).FirstOrDefault(candidate => candidate.ServerId == server.Id);
            if (pool is null || server.PostingMode == PostingMode.Disabled) {
                return await PostChecker.CheckAsync(draft, identity, server, null, cancellationToken);
            }

            try {
                await using var lease = await pool.Pool.LeaseAsync(ConnectionPurpose.Read, cancellationToken);
                return await PostChecker.CheckAsync(draft, identity, server, lease.Connection, cancellationToken);
            } catch (NntpException ex) {
                var checks = (await PostChecker.CheckAsync(draft, identity, server, null, cancellationToken)).ToList();
                checks.Add(new PostCheckDto(PostSeverity.Error, $"Could not reach {server.Name}: {ex.Message}"));
                return checks;
            }
        }

        /// <summary>A 440 shows next to the server's posting setting, as the server's own words.</summary>
        private async Task RecordRefusalAsync(Guid serverId, string message, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            await db.Servers.Where(server => server.Id == serverId).ExecuteUpdateAsync(setters => setters
                .SetProperty(server => server.PostingReport, message.Length > 480 ? message[..480] : message)
                .SetProperty(server => server.PostingCheckedAt, _time.GetUtcNow()), cancellationToken);
        }
    }
}
