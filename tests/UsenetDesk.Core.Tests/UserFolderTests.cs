using UsenetDesk.Core.Paths;

namespace UsenetDesk.Core.Tests {
    public sealed class UserFolderTests : IDisposable {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "usenetdesk-test-" + Guid.NewGuid().ToString("N"));

        public void Dispose() {
            if (Directory.Exists(_root)) {
                Directory.Delete(_root, recursive: true);
            }
        }

        [Fact]
        public void PathsLiveUnderTheRoot() {
            var folder = new UserFolder(_root);

            Assert.Equal(Path.Combine(_root, "config.json"), folder.ConfigFile);
            Assert.Equal(Path.Combine(_root, "db", "usenetdesk.db"), folder.DatabaseFile);
            Assert.Equal(Path.Combine(_root, "run", "usenetdeskd.sock"), folder.SocketFile);
            Assert.Equal(Path.Combine(_root, "secrets", "master.key"), folder.MasterKeyFile);
        }

        [Fact]
        public void EnsureCreatedMakesEveryDirectoryPrivate() {
            var folder = new UserFolder(_root);

            folder.EnsureCreated();

            const UnixFileMode expected = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
            foreach (var directory in new[] { folder.Root, folder.SecretsDirectory, folder.DatabaseDirectory, folder.RunDirectory }) {
                Assert.Equal(expected, File.GetUnixFileMode(directory));
            }
        }

        [Fact]
        public void EnsureCreatedTightensAnExistingLooseFolder() {
            Directory.CreateDirectory(_root);
            File.SetUnixFileMode(_root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.OtherRead);

            new UserFolder(_root).EnsureCreated();

            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(_root));
        }

        [Fact]
        public void BlankRootIsRejected() {
            Assert.Throws<ArgumentException>(() => new UserFolder(" "));
        }

        [Fact]
        public void DefaultHonoursTheEnvironmentOverride() {
            var previous = Environment.GetEnvironmentVariable("USENETDESK_HOME");
            try {
                Environment.SetEnvironmentVariable("USENETDESK_HOME", _root);
                Assert.Equal(_root, UserFolder.Default().Root);
            } finally {
                Environment.SetEnvironmentVariable("USENETDESK_HOME", previous);
            }
        }
    }
}
