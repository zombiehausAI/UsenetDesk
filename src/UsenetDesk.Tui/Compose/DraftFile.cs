using System.Text;
using UsenetDesk.Core.Api;

namespace UsenetDesk.Tui.Compose {
    /// <summary>The text the editor sees: two header lines, a blank line, then the body. Only these two headers can be changed here.</summary>
    public static class DraftFile {
        public static string Format(DraftDto draft) {
            return $"Newsgroups: {draft.Newsgroups}\nSubject: {draft.Subject}\n\n{draft.Body}";
        }

        public static DraftParts Parse(string text) {
            var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
            var newsgroups = string.Empty;
            var subject = string.Empty;
            var index = 0;
            for (; index < lines.Length && lines[index].Length > 0; index++) {
                var colon = lines[index].IndexOf(':', StringComparison.Ordinal);
                if (colon < 0) {
                    continue;
                }

                var name = lines[index][..colon].Trim();
                var value = lines[index][(colon + 1)..].Trim();
                if (name.Equals("Newsgroups", StringComparison.OrdinalIgnoreCase)) {
                    newsgroups = value;
                } else if (name.Equals("Subject", StringComparison.OrdinalIgnoreCase)) {
                    subject = value;
                }
            }

            var body = new StringBuilder(string.Join('\n', lines.Skip(index + 1)));
            return new DraftParts(newsgroups, subject, body.ToString().TrimEnd('\n'));
        }
    }
}
