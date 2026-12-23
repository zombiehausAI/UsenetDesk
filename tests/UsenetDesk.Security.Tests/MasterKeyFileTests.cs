using UsenetDesk.Core.Secrets;

namespace UsenetDesk.Security.Tests {
    public sealed class MasterKeyFileTests : IDisposable {
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "usenetdesk-key-" + Guid.NewGuid().ToString("N"));

        private string KeyPath => Path.Combine(_directory, "secrets", "master.key");

        public void Dispose() {
            if (Directory.Exists(_directory)) {
                Directory.Delete(_directory, recursive: true);
            }
        }

        [Fact]
        public void FirstUseCreatesAPrivateKeyFile() {
            var file = new MasterKeyFile(KeyPath, TestCost.Fast);

            var key = file.LoadOrCreate();

            Assert.Equal(32, key.Length);
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(KeyPath));
        }

        [Fact]
        public void TheSameKeyComesBackNextTime() {
            var file = new MasterKeyFile(KeyPath, TestCost.Fast);

            Assert.Equal(file.LoadOrCreate(), file.LoadOrCreate());
        }

        [Fact]
        public void PassphraseProtectsTheKeyWithoutChangingIt() {
            var file = new MasterKeyFile(KeyPath, TestCost.Fast);
            var original = file.LoadOrCreate();

            file.SetPassphrase(null, "open sesame");

            Assert.True(file.IsPassphraseProtected);
            Assert.Equal(original, file.LoadOrCreate("open sesame"));
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(KeyPath));
        }

        [Fact]
        public void LockedKeyNeedsThePassphrase() {
            var file = new MasterKeyFile(KeyPath, TestCost.Fast);
            file.LoadOrCreate("open sesame");

            Assert.Throws<SecretException>(() => file.LoadOrCreate());
            Assert.Throws<SecretException>(() => file.LoadOrCreate("wrong"));
        }

        [Fact]
        public void PassphraseCanBeRemoved() {
            var file = new MasterKeyFile(KeyPath, TestCost.Fast);
            var original = file.LoadOrCreate("open sesame");

            file.SetPassphrase("open sesame", null);

            Assert.False(file.IsPassphraseProtected);
            Assert.Equal(original, file.LoadOrCreate());
        }

        [Fact]
        public void DamagedFileGivesAFriendlyError() {
            Directory.CreateDirectory(Path.GetDirectoryName(KeyPath)!);
            File.WriteAllText(KeyPath, "garbage");

            Assert.Throws<SecretException>(() => new MasterKeyFile(KeyPath, TestCost.Fast).LoadOrCreate());
        }
    }
}
