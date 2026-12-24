namespace UsenetDesk.Downloads.Tools {
    /// <summary>Decides, before anything is written, whether an archive is safe to unpack.</summary>
    public static class ArchiveRules {
        public const int MaxEntries = 200_000;

        /// <summary>Returns a plain-language reason to refuse, or null if it looks safe.</summary>
        public static string? Refusal(IReadOnlyList<ArchiveEntry> entries, long archiveBytes, long freeDiskBytes) {
            if (entries.Count > MaxEntries) {
                return "The archive lists an absurd number of files, which is a sign of a malicious archive.";
            }

            foreach (var entry in entries) {
                if (IsUnsafePath(entry.Path)) {
                    return $"The archive tries to write outside its folder (\"{Shorten(entry.Path)}\"), so it was not unpacked.";
                }

                if (entry.IsSymlink) {
                    return $"The archive contains a symbolic link (\"{Shorten(entry.Path)}\"), which could point at your own files, so it was not unpacked.";
                }
            }

            var total = entries.Where(e => !e.IsDirectory).Sum(e => e.Size);
            if (total > freeDiskBytes - (256L * 1024 * 1024)) {
                return "There is not enough free disk space to unpack this.";
            }

            if (archiveBytes > 0 && total / Math.Max(1, archiveBytes) > 1000 && total > 4L * 1024 * 1024 * 1024) {
                return "The archive would expand to thousands of times its size, which is a sign of a decompression bomb.";
            }

            return null;
        }

        public static bool IsUnsafePath(string path) {
            var normalised = path.Replace('\\', '/');
            return normalised.StartsWith('/') || (normalised.Length > 1 && normalised[1] == ':') || normalised.Split('/').Any(part => part == "..");
        }

        private static string Shorten(string text) {
            var clean = UsenetDesk.Core.Text.TextSanitizer.ForSingleLine(text);
            return clean.Length > 60 ? clean[..60] + "…" : clean;
        }
    }
}
