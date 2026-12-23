using Microsoft.EntityFrameworkCore;

namespace UsenetDesk.Data.Sqlite {
    public static class SqliteOptions {
        public static DbContextOptions<UsenetDeskDbContext> For(string databasePath) {
            return new DbContextOptionsBuilder<UsenetDeskDbContext>()
                .UseSqlite($"Data Source={databasePath};Pooling=True", sqlite => sqlite.MigrationsAssembly(typeof(SqliteOptions).Assembly.FullName))
                .AddInterceptors(new SqlitePragmaInterceptor())
                .Options;
        }
    }
}
