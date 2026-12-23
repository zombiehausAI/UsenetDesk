using Microsoft.EntityFrameworkCore.Design;

namespace UsenetDesk.Data.Sqlite {
    /// <summary>Used only by `dotnet ef` when generating migrations.</summary>
    public sealed class DesignTimeContextFactory : IDesignTimeDbContextFactory<UsenetDeskDbContext> {
        public UsenetDeskDbContext CreateDbContext(string[] args) {
            return new UsenetDeskDbContext(SqliteOptions.For("design-time.db"));
        }
    }
}
