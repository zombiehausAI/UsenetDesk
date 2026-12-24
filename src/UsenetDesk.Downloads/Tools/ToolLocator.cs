namespace UsenetDesk.Downloads.Tools {
    public static class ToolLocator {
        /// <summary>Finds the first of the given program names on PATH, or null.</summary>
        public static string? Find(IEnumerable<string> names, string? path = null) {
            var directories = (path ?? Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(':', StringSplitOptions.RemoveEmptyEntries);
            foreach (var name in names) {
                foreach (var directory in directories) {
                    var candidate = Path.Combine(directory, name);
                    if (File.Exists(candidate) && (File.GetUnixFileMode(candidate) & UnixFileMode.UserExecute) != 0) {
                        return candidate;
                    }
                }
            }

            return null;
        }

        public static string? Par2() {
            return Find(["par2", "par2cmdline"]);
        }

        public static string? SevenZip() {
            return Find(["7zz", "7z", "7za"]);
        }
    }
}
