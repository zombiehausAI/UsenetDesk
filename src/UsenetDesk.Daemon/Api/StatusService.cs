using System.Diagnostics;
using System.Reflection;
using UsenetDesk.Core.Api;
using UsenetDesk.Daemon.Secrets;

namespace UsenetDesk.Daemon.Api {
    public sealed class StatusService {
        private readonly SecretVault _vault;
        private readonly DateTimeOffset _startedAt = DateTimeOffset.UtcNow;

        public StatusService(SecretVault vault) {
            _vault = vault;
        }

        public bool DatabaseReady { get; set; }

        public DaemonStatus Current() {
            var version = typeof(StatusService).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
            return new DaemonStatus(version.Split('+')[0], _startedAt, Environment.ProcessId, _vault.IsLocked, DatabaseReady);
        }
    }
}
