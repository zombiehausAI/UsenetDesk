using UsenetDesk.Client;

namespace UsenetDesk.UI.State {
    /// <summary>
    /// Pictures from messages, kept in memory so the webview can fetch them through the app's own "usenetdesk" scheme.
    /// They are loaded only when asked for, size-limited, and the oldest are dropped first.
    /// </summary>
    public sealed class ImageCache {
        public const long MaxOneBytes = 20L * 1024 * 1024;
        public const long MaxTotalBytes = 96L * 1024 * 1024;
        private readonly object _gate = new();
        private readonly Dictionary<string, (byte[] Data, string ContentType)> _items = new();
        private readonly LinkedList<string> _order = new();
        private long _total;

        public static string UrlFor(Guid articleId, int index) {
            return $"usenetdesk://attachment/{articleId}/{index}";
        }

        public async Task<ImageLoad> EnsureAsync(IDeskBackend backend, Guid articleId, int index, long declaredSize) {
            var url = UrlFor(articleId, index);
            if (TryGet(url, out _, out _)) {
                return ImageLoad.Ready;
            }

            if (declaredSize > MaxOneBytes) {
                return ImageLoad.TooLarge;
            }

            try {
                var data = await backend.GetAttachmentAsync(articleId, index, CancellationToken.None);
                if (data.Data.Length > MaxOneBytes) {
                    return ImageLoad.TooLarge;
                }

                Add(url, data.Data, data.ContentType);
                return ImageLoad.Ready;
            } catch (Exception ex) when (FailureReader.From(ex) is not null) {
                return ImageLoad.Failed;
            }
        }

        public bool TryGet(string url, out byte[] data, out string contentType) {
            lock (_gate) {
                if (_items.TryGetValue(url, out var item)) {
                    _order.Remove(url);
                    _order.AddLast(url);
                    (data, contentType) = item;
                    return true;
                }
            }

            (data, contentType) = ([], "application/octet-stream");
            return false;
        }

        private void Add(string url, byte[] data, string contentType) {
            lock (_gate) {
                if (_items.Remove(url, out var old)) {
                    _total -= old.Data.Length;
                    _order.Remove(url);
                }

                _items[url] = (data, contentType);
                _order.AddLast(url);
                _total += data.Length;
                while (_total > MaxTotalBytes && _order.First is { } oldest) {
                    _total -= _items[oldest.Value].Data.Length;
                    _items.Remove(oldest.Value);
                    _order.RemoveFirst();
                }
            }
        }
    }
}
