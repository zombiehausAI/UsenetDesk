using System.Globalization;

namespace UsenetDesk.UI.State {
    public static class ByteSize {
        /// <summary>Sizes the way people say them: 1.4 GB, 48 MB, 12 KB.</summary>
        public static string Format(long bytes) {
            return bytes switch {
                >= 1_000_000_000 => string.Create(CultureInfo.InvariantCulture, $"{bytes / 1_000_000_000.0:0.#} GB"),
                >= 1_000_000 => string.Create(CultureInfo.InvariantCulture, $"{bytes / 1_000_000.0:0.#} MB"),
                >= 1_000 => string.Create(CultureInfo.InvariantCulture, $"{bytes / 1_000.0:0.#} KB"),
                _ => string.Create(CultureInfo.InvariantCulture, $"{Math.Max(bytes, 0)} B"),
            };
        }
    }
}
