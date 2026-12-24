using System.Text;

namespace UsenetDesk.Downloads.Files {
    /// <summary>Names that come from Usenet are untrusted: they may contain paths, control characters or tricks.</summary>
    public static class SafeFileName {
        private const int MaxBytes = 180;

        public static string Clean(string? name) {
            var leaf = Path.GetFileName((name ?? string.Empty).Replace('\\', '/'));
            var cleaned = new StringBuilder();
            foreach (var c in leaf) {
                if (!char.IsControl(c) && c is not (':' or '*' or '?' or '"' or '<' or '>' or '|' or '\u202e')) {
                    cleaned.Append(c);
                }
            }

            var result = cleaned.ToString().Trim(' ', '.');
            if (result.Length == 0) {
                return "file";
            }

            while (Encoding.UTF8.GetByteCount(result) > MaxBytes) {
                var extension = Path.GetExtension(result);
                var stem = result[..^extension.Length];
                result = stem[..^1] + extension;
                if (stem.Length <= 1) {
                    break;
                }
            }

            return result;
        }

        /// <summary>A path inside the folder that does not overwrite anything: "name.ext", then "name (2).ext", and so on.</summary>
        public static string UniquePath(string directory, string name) {
            var stem = Path.GetFileNameWithoutExtension(name);
            var extension = Path.GetExtension(name);
            var path = Path.Combine(directory, name);
            for (var n = 2; File.Exists(path) || Directory.Exists(path); n++) {
                path = Path.Combine(directory, $"{stem} ({n}){extension}");
            }

            return path;
        }
    }
}
