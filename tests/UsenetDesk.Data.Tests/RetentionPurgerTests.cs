using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Groups;
using UsenetDesk.Core.Retention;
using UsenetDesk.Core.Servers;
using UsenetDesk.Data.Retention;

namespace UsenetDesk.Data.Tests {
    public sealed class RetentionPurgerTests {
        private static readonly DateTimeOffset Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        private static async Task<(Guid Old, Guid Fresh)> SeedAsync(TestDatabase database, Newsgroup group, ServerGroup[] serverGroups) {
            await using var db = database.Factory.CreateDbContext();
            db.Newsgroups.Add(group);
            foreach (var serverGroup in serverGroups) {
                var server = new Server { Name = "s", Host = "h" };
                db.Servers.Add(server);
                serverGroup.ServerId = server.Id;
                serverGroup.NewsgroupId = group.Id;
                db.ServerGroups.Add(serverGroup);
            }

            var old = new Article { MessageId = "<old@x>", Subject = "s", From = "f", Date = Now.AddDays(-60) };
            var fresh = new Article { MessageId = "<fresh@x>", Subject = "s", From = "f", Date = Now.AddDays(-5) };
            db.Articles.AddRange(old, fresh);
            foreach (var serverGroup in serverGroups) {
                db.ArticleLocations.Add(new ArticleLocation { ArticleId = old.Id, ServerGroupId = serverGroup.Id, ArticleNumber = 1 });
                db.ArticleLocations.Add(new ArticleLocation { ArticleId = fresh.Id, ServerGroupId = serverGroup.Id, ArticleNumber = 2 });
            }

            await db.SaveChangesAsync();
            return (old.Id, fresh.Id);
        }

        [Fact]
        public async Task OldArticlesAreRemovedAndRecentOnesKept() {
            using var database = await TestDatabase.CreateAsync();
            await SeedAsync(database, new Newsgroup { Name = "alt.test" }, [new ServerGroup()]);

            var result = await new RetentionPurger(database.Factory).PurgeAsync(RetentionPeriod.Default, Now, CancellationToken.None);

            Assert.Equal(1, result.ArticlesRemoved);
            Assert.Equal(1, result.LocationsRemoved);
            await using var db = database.Factory.CreateDbContext();
            Assert.Equal(["<fresh@x>"], await db.Articles.Select(article => article.MessageId).ToListAsync(cancellationToken: TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task GroupOverrideKeepsOlderArticles() {
            using var database = await TestDatabase.CreateAsync();
            var group = new Newsgroup { Name = "alt.test", Retention = new RetentionPeriod(1, RetentionUnit.Years) };
            await SeedAsync(database, group, [new ServerGroup()]);

            var result = await new RetentionPurger(database.Factory).PurgeAsync(RetentionPeriod.Default, Now, CancellationToken.None);

            Assert.Equal(0, result.ArticlesRemoved);
            await using var db = database.Factory.CreateDbContext();
            Assert.Equal(2, await db.Articles.CountAsync(cancellationToken: TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task ArticleStaysWhileAnotherGroupStillHoldsItInRange() {
            using var database = await TestDatabase.CreateAsync();
            Guid oldId;
            await using (var db = database.Factory.CreateDbContext()) {
                var server = new Server { Name = "s", Host = "h" };
                var shortGroup = new Newsgroup { Name = "alt.short" };
                var longGroup = new Newsgroup { Name = "alt.long", Retention = new RetentionPeriod(1, RetentionUnit.Years) };
                var shortCopy = new ServerGroup { ServerId = server.Id, NewsgroupId = shortGroup.Id };
                var longCopy = new ServerGroup { ServerId = server.Id, NewsgroupId = longGroup.Id };
                var crossposted = new Article { MessageId = "<cross@x>", Subject = "s", From = "f", Date = Now.AddDays(-60) };
                oldId = crossposted.Id;
                db.AddRange(server, shortGroup, longGroup, shortCopy, longCopy, crossposted);
                db.ArticleLocations.AddRange(
                    new ArticleLocation { ArticleId = crossposted.Id, ServerGroupId = shortCopy.Id, ArticleNumber = 1 },
                    new ArticleLocation { ArticleId = crossposted.Id, ServerGroupId = longCopy.Id, ArticleNumber = 1 });
                await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            var result = await new RetentionPurger(database.Factory).PurgeAsync(RetentionPeriod.Default, Now, CancellationToken.None);

            Assert.Equal(0, result.ArticlesRemoved);
            Assert.Equal(1, result.LocationsRemoved);
            await using var read = database.Factory.CreateDbContext();
            Assert.Single(await read.ArticleLocations.Where(location => location.ArticleId == oldId).ToListAsync(cancellationToken: TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task SameArticleOnTwoServersLosesBothLocationsTogether() {
            using var database = await TestDatabase.CreateAsync();
            await SeedAsync(database, new Newsgroup { Name = "alt.test" }, [new ServerGroup(), new ServerGroup()]);
            await using (var db = database.Factory.CreateDbContext()) {
                Assert.Equal(4, await db.ArticleLocations.CountAsync(cancellationToken: TestContext.Current.CancellationToken));
            }

            var result = await new RetentionPurger(database.Factory).PurgeAsync(RetentionPeriod.Default, Now, CancellationToken.None);

            Assert.Equal(1, result.ArticlesRemoved);
            Assert.Equal(2, result.LocationsRemoved);
        }
    }
}
