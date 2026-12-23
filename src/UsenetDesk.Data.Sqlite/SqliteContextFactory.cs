using Microsoft.EntityFrameworkCore;

namespace UsenetDesk.Data.Sqlite {
    public sealed class SqliteContextFactory : IDbContextFactory<UsenetDeskDbContext> {
        private readonly DbContextOptions<UsenetDeskDbContext> _options;

        public SqliteContextFactory(string databasePath) {
            _options = SqliteOptions.For(databasePath);
        }

        public UsenetDeskDbContext CreateDbContext() {
            return new UsenetDeskDbContext(_options);
        }
    }
}
