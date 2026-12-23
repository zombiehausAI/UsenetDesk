using System.Globalization;
using System.Text;

namespace UsenetDesk.Daemon.Posting {
    /// <summary>Builds the quoted text for a reply: an attribution line, then the original with "> " in front, wrapped, without the original signature.</summary>
    public static class ReplyQuoter {
        public const int WrapColumn = 72;

        public static string Quote(string from, DateTimeOffset date, string originalBody) {
            var attribution = string.Create(CultureInfo.InvariantCulture, $"On {date.UtcDateTime:ddd, d MMM yyyy HH:mm} UTC, {from} wrote:");
            var output = new StringBuilder(attribution).Append('\n');
            foreach (var line in WithoutSignature(originalBody).Split('\n')) {
                var trimmed = line.TrimEnd('\r');
                var quoted = trimmed.StartsWith('>') ? ">" + trimmed : "> " + trimmed;
                foreach (var piece in Wrap(quoted)) {
                    output.Append(piece.TrimEnd()).Append('\n');
                }
            }

            return output.ToString().TrimEnd('\n', ' ') + "\n\n";
        }

        public static string WithoutSignature(string body) {
            var lines = body.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
            var cut = Array.FindLastIndex(lines, line => line == "-- ");
            return cut >= 0 ? string.Join('\n', lines[..cut]).TrimEnd('\n') : body.TrimEnd('\n');
        }

        private static IEnumerable<string> Wrap(string line) {
            if (line.Length <= WrapColumn) {
                yield return line;
                yield break;
            }

            var prefixLength = 0;
            while (prefixLength < line.Length && (line[prefixLength] == '>' || line[prefixLength] == ' ')) {
                prefixLength++;
            }

            var prefix = prefixLength > 0 ? line[..prefixLength].TrimEnd() + " " : "> ";
            var remaining = line[prefixLength..];
            while (prefix.Length + remaining.Length > WrapColumn) {
                var limit = WrapColumn - prefix.Length;
                var cut = remaining.LastIndexOf(' ', Math.Min(limit, remaining.Length - 1));
                if (cut <= 0) {
                    cut = limit;
                }

                yield return prefix + remaining[..cut].TrimEnd();
                remaining = remaining[cut..].TrimStart();
            }

            yield return prefix + remaining;
        }
    }
}
