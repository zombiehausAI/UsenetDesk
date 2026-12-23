using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Settings;

namespace UsenetDesk.Data.Settings {
    /// <summary>Settings kept in the database as JSON values.</summary>
    public sealed class DbSettingsStore : ISettingsStore {
        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;

        public DbSettingsStore(IDbContextFactory<UsenetDeskDbContext> factory) {
            _factory = factory;
        }

        public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var setting = await db.Settings.AsNoTracking().FirstOrDefaultAsync(row => row.Key == key, cancellationToken);
            return setting is null ? default : JsonSerializer.Deserialize<T>(setting.Value);
        }

        public async Task SetAsync<T>(string key, T value, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var json = JsonSerializer.Serialize(value);
            var setting = await db.Settings.FirstOrDefaultAsync(row => row.Key == key, cancellationToken);
            if (setting is null) {
                db.Settings.Add(new Setting { Key = key, Value = json });
            } else {
                setting.Value = json;
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        public async Task RemoveAsync(string key, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            await db.Settings.Where(row => row.Key == key).ExecuteDeleteAsync(cancellationToken);
        }

        public async Task<IReadOnlyDictionary<string, string>> GetAllAsync(CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            return await db.Settings.AsNoTracking().ToDictionaryAsync(row => row.Key, row => row.Value, cancellationToken);
        }
    }
}
