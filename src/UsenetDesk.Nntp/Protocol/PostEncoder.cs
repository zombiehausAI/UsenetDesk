using System.Text;

namespace UsenetDesk.Nntp.Protocol {
    /// <summary>Prepares article text for the wire: CRLF line endings, dot-stuffing and the final ".".</summary>
    public static class PostEncoder {
        public static byte[] Encode(string article) {
            var normalized = article.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
            var output = new StringBuilder(normalized.Length + 16);
            foreach (var line in normalized.TrimEnd('\n').Split('\n')) {
                if (line.StartsWith('.')) {
                    output.Append('.');
                }

                output.Append(line).Append("\r\n");
            }

            output.Append(".\r\n");
            return Encoding.UTF8.GetBytes(output.ToString());
        }
    }
}
