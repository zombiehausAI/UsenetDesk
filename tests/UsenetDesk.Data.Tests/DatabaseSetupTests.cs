using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Groups;
using UsenetDesk.Core.Retention;

namespace UsenetDesk.Data.Tests {
    public sealed class DatabaseSetupTests {
        [Fact]
        public async Task MigrationCreatesTheSchemaInWalMode() {
            using var database = await TestDatabase.CreateAsync();
            await using var db = database.Factory.CreateDbContext();

            var mode = await db.Database.SqlQueryRaw<string>("PRAGMA journal_mode").ToListAsync(cancellationToken: TestContext.Current.CancellationToken);
            var foreignKeys = await db.Database.SqlQueryRaw<long>("PRAGMA foreign_keys").ToListAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal("wal", mode.Single());
            Assert.Equal(1, foreignKeys.Single());
            Assert.Empty(await db.Database.GetPendingMigrationsAsync(cancellationToken: TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task MessageIdIsUnique() {
            using var database = await TestDatabase.CreateAsync();
            await using var db = database.Factory.CreateDbContext();
            db.Articles.Add(new Article { MessageId = "<a@x>", Subject = "s", From = "f" });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);

            await using var second = database.Factory.CreateDbContext();
            second.Articles.Add(new Article { MessageId = "<a@x>", Subject = "other", From = "f" });

            await Assert.ThrowsAsync<DbUpdateException>(() => second.SaveChangesAsync(TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task TimesKeepTheirOrderAndInstant() {
            using var database = await TestDatabase.CreateAsync();
            var early = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
            var late = early.AddDays(400);
            await using (var db = database.Factory.CreateDbContext()) {
                db.Articles.AddRange(
                    new Article { MessageId = "<late@x>", Subject = "s", From = "f", Date = late },
                    new Article { MessageId = "<early@x>", Subject = "s", From = "f", Date = early });
                await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            await using var read = database.Factory.CreateDbContext();
            var ordered = await read.Articles.OrderBy(article => article.Date).ToListAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(["<early@x>", "<late@x>"], ordered.Select(article => article.MessageId));
            Assert.Equal(early, ordered[0].Date);
        }

        [Fact]
        public async Task GroupRetentionOverrideIsStored() {
            using var database = await TestDatabase.CreateAsync();
            await using (var db = database.Factory.CreateDbContext()) {
                db.Newsgroups.Add(new Newsgroup { Name = "alt.test", Retention = new RetentionPeriod(3, RetentionUnit.Months) });
                db.Newsgroups.Add(new Newsgroup { Name = "alt.other" });
                await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            await using var read = database.Factory.CreateDbContext();
            var groups = await read.Newsgroups.OrderBy(group => group.Name).ToListAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Null(groups[0].Retention);
            Assert.Equal(new RetentionPeriod(3, RetentionUnit.Months), groups[1].Retention);
        }
    }
}
