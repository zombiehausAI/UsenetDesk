using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace UsenetDesk.Data.Sqlite {
    /// <summary>Applies the settings every SQLite connection needs: WAL for concurrent readers, enforced foreign keys, a busy wait.</summary>
    public sealed class SqlitePragmaInterceptor : DbConnectionInterceptor {
        private const string Pragmas = "PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON; PRAGMA synchronous=NORMAL; PRAGMA busy_timeout=5000;";

        public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData) {
            Apply(connection);
        }

        public override Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default) {
            Apply(connection);
            return Task.CompletedTask;
        }

        private static void Apply(DbConnection connection) {
            using var command = connection.CreateCommand();
            command.CommandText = Pragmas;
            command.ExecuteNonQuery();
        }
    }
}
