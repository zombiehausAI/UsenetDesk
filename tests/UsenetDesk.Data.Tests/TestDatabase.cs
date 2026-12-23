using Microsoft.Data.Sqlite;
using UsenetDesk.Data.Sqlite;

namespace UsenetDesk.Data.Tests {
    /// <summary>A throwaway migrated SQLite database in a temp folder.</summary>
    internal sealed class TestDatabase : IDisposable {
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "usenetdesk-db-" + Guid.NewGuid().ToString("N"));

        private TestDatabase() {
            Directory.CreateDirectory(_directory);
            FilePath = Path.Combine(_directory, "test.db");
            Factory = new SqliteContextFactory(FilePath);
        }

        public string FilePath { get; }

        public SqliteContextFactory Factory { get; }

        public static async Task<TestDatabase> CreateAsync() {
            var database = new TestDatabase();
            await new SqliteMigrator(database.Factory).MigrateAsync(CancellationToken.None);
            return database;
        }

        public void Dispose() {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(_directory)) {
                Directory.Delete(_directory, recursive: true);
            }
        }
    }
}
