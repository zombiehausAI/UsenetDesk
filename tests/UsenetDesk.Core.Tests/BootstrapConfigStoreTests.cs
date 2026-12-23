using UsenetDesk.Core.Config;
using UsenetDesk.Core.Paths;
using UsenetDesk.Core.Retention;

namespace UsenetDesk.Core.Tests {
    public sealed class BootstrapConfigStoreTests : IDisposable {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "usenetdesk-cfg-" + Guid.NewGuid().ToString("N"));

        public void Dispose() {
            if (Directory.Exists(_root)) {
                Directory.Delete(_root, recursive: true);
            }
        }

        [Fact]
        public void MissingFileGivesDefaults() {
            var config = new BootstrapConfigStore(new UserFolder(_root)).Load();

            Assert.Equal("sqlite", config.DatabaseProvider);
            Assert.Equal(RetentionPeriod.Default, config.DefaultRetention);
            Assert.True(config.CheckForUpdates);
        }

        [Fact]
        public void EverySettingRoundTrips() {
            var store = new BootstrapConfigStore(new UserFolder(_root));
            var written = new BootstrapConfig {
                DatabasePath = "/data/ud.db",
                DefaultRetention = new RetentionPeriod(6, RetentionUnit.Months),
                CheckForUpdates = false,
                Theme = "midnight",
            };

            store.Save(written);
            var read = store.Load();

            Assert.Equal(written.DatabasePath, read.DatabasePath);
            Assert.Equal(written.DefaultRetention, read.DefaultRetention);
            Assert.Equal(written.CheckForUpdates, read.CheckForUpdates);
            Assert.Equal(written.Theme, read.Theme);
            Assert.Equal(written.SchemaVersion, read.SchemaVersion);
        }

        [Fact]
        public void SavedFileIsPrivate() {
            var folder = new UserFolder(_root);
            new BootstrapConfigStore(folder).Save(new BootstrapConfig());

            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(folder.ConfigFile));
        }

        [Fact]
        public void DamagedFileGivesAnErrorThatSaysWhatToDo() {
            var folder = new UserFolder(_root);
            folder.EnsureCreated();
            File.WriteAllText(folder.ConfigFile, "{ not json");

            var error = Assert.Throws<InvalidDataException>(() => new BootstrapConfigStore(folder).Load());
            Assert.Contains("Fix or delete", error.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void NewerSchemaIsRefused() {
            var folder = new UserFolder(_root);
            folder.EnsureCreated();
            File.WriteAllText(folder.ConfigFile, "{\"schemaVersion\": 99, \"defaultRetention\": {\"amount\": 1, \"unit\": \"Days\"}}");

            Assert.Throws<InvalidDataException>(() => new BootstrapConfigStore(folder).Load());
        }
    }
}
