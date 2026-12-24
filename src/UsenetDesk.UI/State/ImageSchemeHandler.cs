namespace UsenetDesk.UI.State {
    /// <summary>Answers the webview's requests for pictures. It serves only what is already in the cache and only image types, never anything else.</summary>
    public sealed class ImageSchemeHandler {
        private readonly ImageCache _cache;

        public ImageSchemeHandler(ImageCache cache) {
            _cache = cache;
        }

        public Stream? Handle(string url, out string? contentType) {
            contentType = null;
            if (_cache.TryGet(url, out var data, out var type) && type.StartsWith("image/", StringComparison.Ordinal) && !type.Contains("svg", StringComparison.OrdinalIgnoreCase)) {
                contentType = type;
                return new MemoryStream(data, writable: false);
            }

            return null;
        }
    }
}
