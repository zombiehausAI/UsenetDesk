using UsenetDesk.Core.Retention;
using UsenetDesk.Data.Settings;

namespace UsenetDesk.Data.Tests {
    public sealed class DbSettingsStoreTests {
        [Fact]
        public async Task ValuesRoundTripAndOverwrite() {
            using var database = await TestDatabase.CreateAsync();
            var store = new DbSettingsStore(database.Factory);

            await store.SetAsync("ui.textScale", 1.25, CancellationToken.None);
            await store.SetAsync("ui.textScale", 1.5, CancellationToken.None);
            await store.SetAsync("posting.defaultRetention", new RetentionPeriod(2, RetentionUnit.Weeks), CancellationToken.None);

            Assert.Equal(1.5, await store.GetAsync<double>("ui.textScale", CancellationToken.None));
            Assert.Equal(new RetentionPeriod(2, RetentionUnit.Weeks), await store.GetAsync<RetentionPeriod>("posting.defaultRetention", CancellationToken.None));
            Assert.Equal(2, (await store.GetAllAsync(CancellationToken.None)).Count);
        }

        [Fact]
        public async Task MissingKeyGivesDefaultAndRemoveWorks() {
            using var database = await TestDatabase.CreateAsync();
            var store = new DbSettingsStore(database.Factory);

            Assert.Null(await store.GetAsync<string>("nope", CancellationToken.None));
            await store.SetAsync("a", "b", CancellationToken.None);
            await store.RemoveAsync("a", CancellationToken.None);
            Assert.Null(await store.GetAsync<string>("a", CancellationToken.None));
        }
    }
}
