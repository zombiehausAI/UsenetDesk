using Microsoft.EntityFrameworkCore;

namespace UsenetDesk.Data.Sqlite {
    /// <summary>Creates the database file if needed and applies any pending migrations.</summary>
    public sealed class SqliteMigrator {
        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;

        public SqliteMigrator(IDbContextFactory<UsenetDeskDbContext> factory) {
            _factory = factory;
        }

        public async Task MigrateAsync(CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            await db.Database.MigrateAsync(cancellationToken);
        }
    }
}
