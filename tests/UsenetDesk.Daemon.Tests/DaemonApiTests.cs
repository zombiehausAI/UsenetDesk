using UsenetDesk.Client;
using UsenetDesk.Core.Api;
using UsenetDesk.Security;

namespace UsenetDesk.Daemon.Tests {
    public sealed class DaemonApiTests {
        [Fact]
        public async Task StatusAnswersOverTheUnixSocket() {
            await using var daemon = await RunningDaemon.StartAsync();

            var status = await daemon.Client.GetStatusAsync(CancellationToken.None);

            Assert.True(status.DatabaseReady);
            Assert.False(status.SecretsLocked);
            Assert.Equal(Environment.ProcessId, status.ProcessId);
            Assert.False(string.IsNullOrEmpty(status.Version));
        }

        [Fact]
        public async Task SocketIsReadableOnlyByTheOwner() {
            await using var daemon = await RunningDaemon.StartAsync();

            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(daemon.Folder.SocketFile));
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(daemon.Folder.RunDirectory));
        }

        [Fact]
        public async Task DatabaseIsCreatedInTheUserFolder() {
            await using var daemon = await RunningDaemon.StartAsync();

            Assert.True(File.Exists(daemon.Folder.DatabaseFile));
            Assert.True(File.Exists(daemon.Folder.MasterKeyFile));
        }

        [Fact]
        public async Task LockedSecretsCanBeUnlockedWithThePassphraseAndClientsAreTold() {
            var folder = RunningDaemon.NewFolder();
            new MasterKeyFile(folder.MasterKeyFile, new Argon2Parameters(64, 1, 1)).LoadOrCreate("open sesame");
            await using var daemon = await RunningDaemon.StartAsync(folder);
            await using var events = new EventsConnection(daemon.Client);
            var told = new TaskCompletionSource<DaemonStatus>();
            events.StatusChanged += status => told.TrySetResult(status);
            await events.StartAsync(CancellationToken.None);

            Assert.True((await daemon.Client.GetStatusAsync(CancellationToken.None)).SecretsLocked);
            Assert.Null(await daemon.Client.UnlockSecretsAsync("wrong", CancellationToken.None));
            Assert.True((await daemon.Client.GetStatusAsync(CancellationToken.None)).SecretsLocked);

            var unlocked = await daemon.Client.UnlockSecretsAsync("open sesame", CancellationToken.None);

            Assert.False(unlocked!.SecretsLocked);
            var pushed = await told.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.False(pushed.SecretsLocked);
        }
    }
}
