namespace UsenetDesk.Core.Api {
    public sealed record DaemonStatus(string Version, DateTimeOffset StartedAt, int ProcessId, bool SecretsLocked, bool DatabaseReady);
}
