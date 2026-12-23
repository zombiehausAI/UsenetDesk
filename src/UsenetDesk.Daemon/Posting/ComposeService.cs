using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Posting;
using UsenetDesk.Core.Settings;
using UsenetDesk.Daemon.Reading;
using UsenetDesk.Data;

namespace UsenetDesk.Daemon.Posting {
    /// <summary>Starts drafts: a new post in a group, or a reply with the original quoted. The Message-ID is chosen now and never changes.</summary>
    public sealed class ComposeService {
        public const string MessageIdDomainKey = "posting.messageIdDomain";

        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;
        private readonly ISettingsStore _settings;
        private readonly DraftService _drafts;
        private readonly IdentityService _identities;
        private readonly ArticleContentService _articles;

        public ComposeService(IDbContextFactory<UsenetDeskDbContext> factory, ISettingsStore settings, DraftService drafts, IdentityService identities, ArticleContentService articles) {
            _factory = factory;
            _settings = settings;
            _drafts = drafts;
            _identities = identities;
            _articles = articles;
        }

        public async Task<DraftDto> NewPostAsync(Guid groupId, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var group = await db.Newsgroups.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == groupId, cancellationToken)
                ?? throw new KeyNotFoundException("That group no longer exists.");
            var identity = await _identities.ResolveAsync(null, cancellationToken);
            return await _drafts.AddAsync(new Draft {
                Kind = DraftKind.NewPost,
                Newsgroups = group.Name,
                IdentityId = identity?.Id,
                ServerId = group.PostingServerId,
                MessageId = await NewMessageIdAsync(cancellationToken),
            }, cancellationToken);
        }

        public async Task<DraftDto> ReplyAsync(Guid articleId, CancellationToken cancellationToken) {
            var original = await _articles.GetAsync(articleId, cancellationToken);
            var identity = await _identities.ResolveAsync(null, cancellationToken);
            return await _drafts.AddAsync(new Draft {
                Kind = DraftKind.Reply,
                Newsgroups = original.Newsgroups,
                Subject = ReferencesBuilder.ReplySubject(original.Subject),
                References = string.Join(' ', ReferencesBuilder.ForReply(original.References, original.MessageId)),
                Body = ReplyQuoter.Quote(original.From, original.Date, original.Body),
                IdentityId = identity?.Id,
                MessageId = await NewMessageIdAsync(cancellationToken),
            }, cancellationToken);
        }

        private async Task<string> NewMessageIdAsync(CancellationToken cancellationToken) {
            return MessageIdGenerator.Create(await _settings.GetAsync<string>(MessageIdDomainKey, cancellationToken));
        }
    }
}
