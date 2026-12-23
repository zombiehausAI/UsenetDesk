using UsenetDesk.Client;
using UsenetDesk.Daemon.Hosting;

namespace UsenetDesk.Daemon.Tests {
    public sealed class ClientAvailabilityTests {
        [Fact]
        public async Task NoDaemonGivesAFriendlyError() {
            var folder = RunningDaemon.NewFolder();
            try {
                using var client = new DaemonClient(folder);

                var error = await Assert.ThrowsAsync<DaemonUnavailableException>(() => client.GetStatusAsync(CancellationToken.None));

                Assert.Contains("not running", error.Message, StringComparison.Ordinal);
                Assert.False(await client.IsRunningAsync(CancellationToken.None));
            } finally {
                Directory.Delete(folder.Root, recursive: true);
            }
        }

        [Fact]
        public async Task LauncherDoesNothingWhenTheDaemonIsAlreadyUp() {
            await using var daemon = await RunningDaemon.StartAsync();

            await new DaemonLauncher(daemon.Client).EnsureRunningAsync(TimeSpan.FromSeconds(1), CancellationToken.None);
        }

        [Fact]
        public async Task LauncherSaysSoWhenTheProgramCannotBeFound() {
            var folder = RunningDaemon.NewFolder();
            var previousPath = Environment.GetEnvironmentVariable("PATH");
            var previousOverride = Environment.GetEnvironmentVariable(DaemonLauncher.OverrideVariable);
            try {
                Environment.SetEnvironmentVariable("PATH", "/nonexistent");
                Environment.SetEnvironmentVariable(DaemonLauncher.OverrideVariable, "/nonexistent/usenetdeskd");
                using var client = new DaemonClient(folder);

                var error = await Assert.ThrowsAsync<DaemonUnavailableException>(() => new DaemonLauncher(client).EnsureRunningAsync(TimeSpan.FromSeconds(1), CancellationToken.None));

                Assert.Contains("was not found", error.Message, StringComparison.Ordinal);
            } finally {
                Environment.SetEnvironmentVariable("PATH", previousPath);
                Environment.SetEnvironmentVariable(DaemonLauncher.OverrideVariable, previousOverride);
                Directory.Delete(folder.Root, recursive: true);
            }
        }

        [Fact]
        public async Task LauncherStartsTheRealDaemonProgramAndItAnswers() {
            var program = Path.Combine(AppContext.BaseDirectory, "usenetdeskd");
            Assert.True(File.Exists(program), "The daemon program should be built next to the tests.");
            var folder = RunningDaemon.NewFolder();
            var previousHome = Environment.GetEnvironmentVariable("USENETDESK_HOME");
            var previousOverride = Environment.GetEnvironmentVariable(DaemonLauncher.OverrideVariable);
            int? startedPid = null;
            try {
                Environment.SetEnvironmentVariable("USENETDESK_HOME", folder.Root);
                Environment.SetEnvironmentVariable(DaemonLauncher.OverrideVariable, program);
                using var client = new DaemonClient(folder);

                await new DaemonLauncher(client).EnsureRunningAsync(TimeSpan.FromSeconds(30), CancellationToken.None);

                var status = await client.GetStatusAsync(CancellationToken.None);
                startedPid = status.ProcessId;
                Assert.NotEqual(Environment.ProcessId, status.ProcessId);
                Assert.True(status.DatabaseReady);
            } finally {
                Environment.SetEnvironmentVariable("USENETDESK_HOME", previousHome);
                Environment.SetEnvironmentVariable(DaemonLauncher.OverrideVariable, previousOverride);
                if (startedPid is int pid) {
                    using var started = System.Diagnostics.Process.GetProcessById(pid);
                    started.Kill();
                    await started.WaitForExitAsync();
                }

                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                Directory.Delete(folder.Root, recursive: true);
            }
        }

        [Fact]
        public void OnlyOneDaemonMayHoldTheLock() {
            var path = Path.Combine(Path.GetTempPath(), "ud-lock-" + Guid.NewGuid().ToString("N"));
            try {
                using var first = SingleInstanceLock.TryAcquire(path);
                Assert.NotNull(first);
                Assert.Null(SingleInstanceLock.TryAcquire(path));
                first.Dispose();
                using var again = SingleInstanceLock.TryAcquire(path);
                Assert.NotNull(again);
            } finally {
                File.Delete(path);
            }
        }
    }
}
