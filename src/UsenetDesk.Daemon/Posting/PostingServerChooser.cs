using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Servers;
using UsenetDesk.Core.Settings;
using UsenetDesk.Daemon.Groups;
using UsenetDesk.Data;

namespace UsenetDesk.Daemon.Posting {
    /// <summary>Picks the server a post goes through: the choice for this message, then the group's server, then the default, then the best server that can post. Never silently switches after a failure.</summary>
    public sealed class PostingServerChooser {
        public const string DefaultServerKey = "posting.defaultServerId";

        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;
        private readonly ISettingsStore _settings;

        public PostingServerChooser(IDbContextFactory<UsenetDeskDbContext> factory, ISettingsStore settings) {
            _factory = factory;
            _settings = settings;
        }

        public async Task<Server?> ChooseAsync(Guid? chosenForThisMessage, string newsgroups, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var servers = await db.Servers.AsNoTracking().OrderBy(server => server.Priority).ToListAsync(cancellationToken);

            if (chosenForThisMessage is Guid explicitId) {
                return servers.FirstOrDefault(server => server.Id == explicitId)
                    ?? throw new KeyNotFoundException("The server you chose no longer exists.");
            }

            foreach (var name in ArticleComposer.SplitGroups(newsgroups).Where(IsValid)) {
                var groupServer = await db.Newsgroups.AsNoTracking().Where(group => group.Name == name).Select(group => group.PostingServerId).FirstOrDefaultAsync(cancellationToken);
                var match = servers.FirstOrDefault(server => server.Id == groupServer);
                if (match is not null) {
                    return match;
                }
            }

            var defaultId = await _settings.GetAsync<Guid?>(DefaultServerKey, cancellationToken);
            return servers.FirstOrDefault(server => server.Id == defaultId && server.CanPost)
                ?? servers.FirstOrDefault(server => server.CanPost);
        }

        private static bool IsValid(string name) {
            try {
                GroupNameRules.RequireName(name);
                return true;
            } catch (ArgumentException) {
                return false;
            }
        }
    }
}
