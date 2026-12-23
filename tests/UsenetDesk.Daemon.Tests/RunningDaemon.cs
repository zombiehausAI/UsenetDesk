using Microsoft.AspNetCore.Builder;
using UsenetDesk.Client;
using UsenetDesk.Core.Paths;
using UsenetDesk.Daemon.Hosting;

namespace UsenetDesk.Daemon.Tests {
    /// <summary>A real daemon on a real Unix socket in a temp folder, plus a client connected to it.</summary>
    internal sealed class RunningDaemon : IAsyncDisposable {
        private readonly WebApplication _app;

        private RunningDaemon(UserFolder folder, WebApplication app) {
            Folder = folder;
            _app = app;
            Client = new DaemonClient(folder);
        }

        public UserFolder Folder { get; }

        public DaemonClient Client { get; }

        public static UserFolder NewFolder() {
            var folder = new UserFolder(Path.Combine(Path.GetTempPath(), "ud-" + Guid.NewGuid().ToString("N")[..12]));
            folder.EnsureCreated();
            return folder;
        }

        public static async Task<RunningDaemon> StartAsync(UserFolder? folder = null) {
            folder ??= NewFolder();
            var app = DaemonHost.Build(folder, []);
            await DaemonHost.PrepareAsync(app, CancellationToken.None);
            await app.StartAsync();
            return new RunningDaemon(folder, app);
        }

        public async ValueTask DisposeAsync() {
            Client.Dispose();
            await _app.StopAsync();
            await _app.DisposeAsync();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (Directory.Exists(Folder.Root)) {
                Directory.Delete(Folder.Root, recursive: true);
            }
        }
    }
}
