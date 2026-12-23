namespace UsenetDesk.Core.Text {
    /// <summary>Identifies images by their first bytes, never by file name or declared type. SVG is deliberately not recognised: it can carry scripts.</summary>
    public static class ImageSniffer {
        private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        /// <summary>Returns "image/png" and so on, or null if the data is not a supported raster image.</summary>
        public static string? Detect(ReadOnlySpan<byte> data) {
            if (data.StartsWith(PngSignature)) {
                return "image/png";
            }

            if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF) {
                return "image/jpeg";
            }

            if (data.Length >= 6 && (data[..6].SequenceEqual("GIF87a"u8) || data[..6].SequenceEqual("GIF89a"u8))) {
                return "image/gif";
            }

            if (data.Length >= 12 && data[..4].SequenceEqual("RIFF"u8) && data[8..12].SequenceEqual("WEBP"u8)) {
                return "image/webp";
            }

            if (data.Length >= 2 && data[0] == (byte)'B' && data[1] == (byte)'M') {
                return "image/bmp";
            }

            return null;
        }
    }
}
