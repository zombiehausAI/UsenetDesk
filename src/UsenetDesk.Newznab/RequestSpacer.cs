namespace UsenetDesk.Newznab {
    /// <summary>Makes requests to one indexer wait their turn, with a minimum gap between them.</summary>
    public sealed class RequestSpacer : IDisposable {
        private readonly SemaphoreSlim _gate = new(1, 1);
        private readonly TimeSpan _gap;
        private readonly TimeProvider _time;
        private DateTimeOffset _next = DateTimeOffset.MinValue;

        public RequestSpacer(TimeSpan gap, TimeProvider time) {
            _gap = gap;
            _time = time;
        }

        public async Task WaitAsync(CancellationToken cancellationToken) {
            await _gate.WaitAsync(cancellationToken);
            try {
                var wait = _next - _time.GetUtcNow();
                if (wait > TimeSpan.Zero) {
                    await Task.Delay(wait, _time, cancellationToken);
                }

                _next = _time.GetUtcNow() + _gap;
            } finally {
                _gate.Release();
            }
        }

        public void Dispose() {
            _gate.Dispose();
        }
    }
}
