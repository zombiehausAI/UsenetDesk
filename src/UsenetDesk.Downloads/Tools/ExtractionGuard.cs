namespace UsenetDesk.Downloads.Tools {
    /// <summary>A last check after unpacking: nothing may link or reach outside the folder, and nothing is left executable.</summary>
    public static class ExtractionGuard {
        public static IReadOnlyList<string> Secure(string root) {
            var rootFull = Path.GetFullPath(root).TrimEnd('/') + "/";
            var files = new List<string>();
            foreach (var path in Directory.EnumerateFileSystemEntries(root, "*", SearchOption.AllDirectories).ToList()) {
                var info = new FileInfo(path);
                if (info.LinkTarget is not null) {
                    info.Delete();
                    continue;
                }

                if (!Path.GetFullPath(path).StartsWith(rootFull, StringComparison.Ordinal)) {
                    info.Delete();
                    continue;
                }

                if (Directory.Exists(path)) {
                    File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                } else {
                    File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                    files.Add(path);
                }
            }

            return files;
        }
    }
}
