using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Groups;
using UsenetDesk.Core.Servers;

namespace UsenetDesk.Data.Tests {
    internal static class IngestFixtures {
        public static readonly DateTimeOffset Now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

        public static ArticleHeader Header(long number, string id, string subject, int daysOld, string from = "alice@example.com", string references = "") {
            return new ArticleHeader(number, id, subject, from, Now.AddDays(-daysOld), references, 1000, 10);
        }

        /// <summary>Creates a server, a group and the server's copy of it. Returns the ids.</summary>
        public static async Task<(Guid ServerGroupId, Guid GroupId)> AddServerGroupAsync(TestDatabase database, string groupName = "alt.test", string serverName = "main") {
            await using var db = database.Factory.CreateDbContext();
            var server = new Server { Name = serverName, Host = "h" };
            var group = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(db.Newsgroups, candidate => candidate.Name == groupName) ?? new Newsgroup { Name = groupName, Subscribed = true };
            var serverGroup = new ServerGroup { ServerId = server.Id, NewsgroupId = group.Id };
            db.Servers.Add(server);
            if (db.Entry(group).State == Microsoft.EntityFrameworkCore.EntityState.Detached) {
                db.Newsgroups.Add(group);
            }

            db.ServerGroups.Add(serverGroup);
            await db.SaveChangesAsync();
            return (serverGroup.Id, group.Id);
        }
    }
}
