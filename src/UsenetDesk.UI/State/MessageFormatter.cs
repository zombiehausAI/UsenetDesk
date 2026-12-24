using System.Text.RegularExpressions;
using UsenetDesk.Core.Text;

namespace UsenetDesk.UI.State {
    /// <summary>
    /// Splits a message into lines and links so the page can draw it as text. The message is never given to the page as HTML,
    /// so nothing inside it can run, load or restyle anything.
    /// </summary>
    public static partial class MessageFormatter {
        [GeneratedRegex(@"https?://[^\s<>""]+", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
        private static partial Regex Link();

        public static IReadOnlyList<BodyLine> Format(string body) {
            return TextSanitizer.ForDisplay(body).Split('\n').Select(line => new BodyLine(line.StartsWith('>'), Pieces(line))).ToList();
        }

        private static List<BodyPiece> Pieces(string line) {
            var pieces = new List<BodyPiece>();
            var position = 0;
            foreach (Match match in Link().Matches(line)) {
                var url = TrimTail(match.Value);
                if (match.Index > position) {
                    pieces.Add(new BodyPiece(line[position..match.Index], null));
                }

                pieces.Add(new BodyPiece(url, url));
                position = match.Index + url.Length;
            }

            if (position < line.Length) {
                pieces.Add(new BodyPiece(line[position..], null));
            }

            return pieces;
        }

        /// <summary>Sentence punctuation after a link is not part of it.</summary>
        private static string TrimTail(string url) {
            var end = url.Length;
            while (end > 0 && url[end - 1] is '.' or ',' or ';' or ':' or '!' or '?' or ')' or ']' or '\'') {
                end--;
            }

            return url[..end];
        }
    }
}
