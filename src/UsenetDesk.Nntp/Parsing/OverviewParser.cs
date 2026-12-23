using System.Globalization;
using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Text;

namespace UsenetDesk.Nntp.Parsing {
    /// <summary>Parses OVER/XOVER lines: number, subject, from, date, message-id, references, bytes, lines (tab separated).</summary>
    public static class OverviewParser {
        public static bool TryParseLine(string line, out ArticleHeader? header) {
            header = null;
            var fields = line.Split('\t');
            if (fields.Length < 8 || !long.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out var number)) {
                return false;
            }

            var messageId = fields[4].Trim();
            if (!MessageIdRules.IsValid(messageId) || !DateHeaderParser.TryParse(fields[3], out var date)) {
                return false;
            }

            _ = long.TryParse(fields[6], NumberStyles.None, CultureInfo.InvariantCulture, out var bytes);
            _ = int.TryParse(fields[7], NumberStyles.None, CultureInfo.InvariantCulture, out var lines);

            header = new ArticleHeader(
                number,
                messageId,
                EncodedWordDecoder.Decode(fields[1]).Trim(),
                EncodedWordDecoder.Decode(fields[2]).Trim(),
                date.ToUniversalTime(),
                fields[5].Trim(),
                bytes,
                lines);
            return true;
        }

        /// <summary>Parses a whole block. Lines that are malformed are skipped and counted, never fatal.</summary>
        public static (IReadOnlyList<ArticleHeader> Headers, int Skipped) ParseBlock(string block) {
            var headers = new List<ArticleHeader>();
            var skipped = 0;
            foreach (var line in block.Split('\n', StringSplitOptions.RemoveEmptyEntries)) {
                if (TryParseLine(line.TrimEnd('\r'), out var header)) {
                    headers.Add(header!);
                } else {
                    skipped++;
                }
            }

            return (headers, skipped);
        }
    }
}
