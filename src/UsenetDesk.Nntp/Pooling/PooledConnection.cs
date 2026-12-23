using UsenetDesk.Nntp.Connections;

namespace UsenetDesk.Nntp.Pooling {
    /// <summary>A leased connection. Dispose returns it to the pool (or closes it if it is no longer healthy).</summary>
    public sealed class PooledConnection : IAsyncDisposable {
        private readonly NntpConnectionPool _pool;
        private readonly ConnectionPurpose _purpose;
        private bool _returned;

        internal PooledConnection(NntpConnectionPool pool, NntpConnection connection, ConnectionPurpose purpose) {
            _pool = pool;
            _purpose = purpose;
            Connection = connection;
        }

        public NntpConnection Connection { get; }

        public ValueTask DisposeAsync() {
            if (_returned) {
                return ValueTask.CompletedTask;
            }

            _returned = true;
            return _pool.ReturnAsync(Connection, _purpose);
        }
    }
}
