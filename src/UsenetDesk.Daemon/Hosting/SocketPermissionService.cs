namespace UsenetDesk.Daemon.Hosting {
    /// <summary>Once the socket exists, restricts it to the owner. The containing folder is already mode 700; this is the second lock.</summary>
    public sealed class SocketPermissionService : IHostedService {
        private readonly string _socketPath;
        private readonly IHostApplicationLifetime _lifetime;

        public SocketPermissionService(string socketPath, IHostApplicationLifetime lifetime) {
            _socketPath = socketPath;
            _lifetime = lifetime;
        }

        public Task StartAsync(CancellationToken cancellationToken) {
            _lifetime.ApplicationStarted.Register(() => {
                if (File.Exists(_socketPath)) {
                    File.SetUnixFileMode(_socketPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                }
            });
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) {
            return Task.CompletedTask;
        }
    }
}
