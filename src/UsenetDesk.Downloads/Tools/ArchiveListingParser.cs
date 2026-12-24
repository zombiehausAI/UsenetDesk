using System.Globalization;

namespace UsenetDesk.Downloads.Tools {
    /// <summary>Reads the output of "7zz l -slt": blocks of "Key = Value" lines, one block per entry after the "----------" line.</summary>
    public static class ArchiveListingParser {
        public static IReadOnlyList<ArchiveEntry> Parse(string output) {
            var entries = new List<ArchiveEntry>();
            var inEntries = false;
            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            void Flush() {
                if (fields.TryGetValue("Path", out var path)) {
                    var attributes = fields.GetValueOrDefault("Attributes", string.Empty);
                    var isDirectory = fields.GetValueOrDefault("Folder", "-") == "+" || attributes.StartsWith('D') || attributes.Contains(" d", StringComparison.Ordinal);
                    entries.Add(new ArchiveEntry(
                        path,
                        long.TryParse(fields.GetValueOrDefault("Size", "0"), CultureInfo.InvariantCulture, out var size) ? size : 0,
                        attributes.Contains(" l", StringComparison.Ordinal) || fields.ContainsKey("Symbolic Link"),
                        fields.GetValueOrDefault("Encrypted", "-") == "+",
                        isDirectory));
                }

                fields.Clear();
            }

            foreach (var raw in output.Split('\n')) {
                var line = raw.TrimEnd('\r');
                if (line == "----------") {
                    inEntries = true;
                } else if (!inEntries) {
                    continue;
                } else if (line.Length == 0) {
                    Flush();
                } else if (line.IndexOf(" = ", StringComparison.Ordinal) is var at and > 0) {
                    fields[line[..at]] = line[(at + 3)..];
                }
            }

            Flush();
            return entries;
        }
    }
}
