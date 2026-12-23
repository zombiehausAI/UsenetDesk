using UsenetDesk.Core.Servers;
using UsenetDesk.Nntp.Connections;

namespace UsenetDesk.Nntp.Pooling {
    /// <summary>
    /// Connections to one server, capped at MaxConnections. Downloads may use at most MaxConnections minus the
    /// reserved count, so the reader always has connections available.
    /// </summary>
    public sealed class NntpConnectionPool : IAsyncDisposable {
        private static readonly TimeSpan IdleLimit = TimeSpan.FromMinutes(4);

        private readonly NntpEndpoint _endpoint;
        private readonly SemaphoreSlim _total;
        private readonly SemaphoreSlim _downloads;
        private readonly Stack<(NntpConnection Connection, DateTimeOffset IdleSince)> _idle = new();
        private readonly object _gate = new();
        private bool _disposed;

        public NntpConnectionPool(NntpEndpoint endpoint, int maxConnections, int reservedForReading) {
            ArgumentOutOfRangeException.ThrowIfLessThan(maxConnections, 1);
            _endpoint = endpoint;
            MaxConnections = maxConnections;
            DownloadLimit = Math.Max(1, maxConnections - Math.Max(0, reservedForReading));
            _total = new SemaphoreSlim(maxConnections, maxConnections);
            _downloads = new SemaphoreSlim(DownloadLimit, DownloadLimit);
        }

        public int MaxConnections { get; }

        public int DownloadLimit { get; }

        /// <summary>What the server reported the last time a connection signed in.</summary>
        public ServerCapabilities? LastCapabilities { get; private set; }

        public async Task<PooledConnection> LeaseAsync(ConnectionPurpose purpose, CancellationToken cancellationToken) {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (purpose == ConnectionPurpose.Download) {
                await _downloads.WaitAsync(cancellationToken);
            }

            try {
                await _total.WaitAsync(cancellationToken);
            } catch {
                if (purpose == ConnectionPurpose.Download) {
                    _downloads.Release();
                }

                throw;
            }

            try {
                return new PooledConnection(this, await TakeOrOpenAsync(cancellationToken), purpose);
            } catch {
                ReleaseSlots(purpose);
                throw;
            }
        }

        internal async ValueTask ReturnAsync(NntpConnection connection, ConnectionPurpose purpose) {
            var keep = false;
            lock (_gate) {
                if (connection.IsHealthy && !_disposed) {
                    _idle.Push((connection, DateTimeOffset.UtcNow));
                    keep = true;
                }
            }

            if (!keep) {
                await connection.DisposeAsync();
            }

            ReleaseSlots(purpose);
        }

        public async ValueTask DisposeAsync() {
            List<NntpConnection> toClose;
            lock (_gate) {
                _disposed = true;
                toClose = _idle.Select(entry => entry.Connection).ToList();
                _idle.Clear();
            }

            foreach (var connection in toClose) {
                await connection.QuitAsync();
                await connection.DisposeAsync();
            }

            _total.Dispose();
            _downloads.Dispose();
        }

        private async Task<NntpConnection> TakeOrOpenAsync(CancellationToken cancellationToken) {
            while (true) {
                NntpConnection? candidate = null;
                var stale = false;
                lock (_gate) {
                    if (_idle.Count > 0) {
                        var entry = _idle.Pop();
                        candidate = entry.Connection;
                        stale = DateTimeOffset.UtcNow - entry.IdleSince > IdleLimit || !entry.Connection.IsHealthy;
                    }
                }

                if (candidate is null) {
                    break;
                }

                if (!stale) {
                    return candidate;
                }

                await candidate.DisposeAsync();
            }

            var connection = await NntpConnection.ConnectAsync(_endpoint, cancellationToken);
            try {
                LastCapabilities = await connection.SignInAsync(_endpoint, cancellationToken);
            } catch {
                await connection.DisposeAsync();
                throw;
            }

            return connection;
        }

        private void ReleaseSlots(ConnectionPurpose purpose) {
            if (_disposed) {
                return;
            }

            _total.Release();
            if (purpose == ConnectionPurpose.Download) {
                _downloads.Release();
            }
        }
    }
}
