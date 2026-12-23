using System.Diagnostics;

namespace UsenetDesk.Client {
    /// <summary>Starts the daemon when a front end finds it is not running.</summary>
    public sealed class DaemonLauncher {
        public const string ExecutableName = "usenetdeskd";
        public const string OverrideVariable = "USENETDESK_DAEMON";

        private readonly DaemonClient _client;

        public DaemonLauncher(DaemonClient client) {
            _client = client;
        }

        /// <summary>
        /// Finds the daemon program. If the override variable is set it is the only place looked at;
        /// otherwise: next to this program, ~/.local/bin, then PATH.
        /// </summary>
        public static string? FindExecutable() {
            var overridePath = Environment.GetEnvironmentVariable(OverrideVariable);
            if (!string.IsNullOrWhiteSpace(overridePath)) {
                return File.Exists(overridePath) ? overridePath : null;
            }

            var candidates = new List<string> {
                Path.Combine(AppContext.BaseDirectory, ExecutableName),
            };
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin", ExecutableName));
            foreach (var directory in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(':', StringSplitOptions.RemoveEmptyEntries)) {
                candidates.Add(Path.Combine(directory, ExecutableName));
            }

            return candidates.FirstOrDefault(File.Exists);
        }

        /// <summary>Makes sure the daemon is answering, starting it if needed and waiting up to the timeout.</summary>
        public async Task EnsureRunningAsync(TimeSpan timeout, CancellationToken cancellationToken) {
            if (await _client.IsRunningAsync(cancellationToken)) {
                return;
            }

            var executable = FindExecutable()
                ?? throw new DaemonUnavailableException("UsenetDesk's background service (usenetdeskd) was not found. Reinstall UsenetDesk, or start usenetdeskd yourself.");

            using var process = Process.Start(new ProcessStartInfo(executable) {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            }) ?? throw new DaemonUnavailableException("The background service could not be started. Try running usenetdeskd in a terminal to see why.");

            var deadline = DateTimeOffset.UtcNow + timeout;
            while (DateTimeOffset.UtcNow < deadline) {
                if (await _client.IsRunningAsync(cancellationToken)) {
                    return;
                }

                if (process.HasExited) {
                    throw new DaemonUnavailableException("The background service stopped right after starting. Run usenetdeskd in a terminal to see why.");
                }

                await Task.Delay(100, cancellationToken);
            }

            throw new DaemonUnavailableException("The background service is taking too long to start. Try again in a moment.");
        }
    }
}
