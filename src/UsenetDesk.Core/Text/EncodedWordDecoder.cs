using System.Text;
using System.Text.RegularExpressions;

namespace UsenetDesk.Core.Text {
    /// <summary>Decodes RFC 2047 "encoded words" (=?utf-8?B?...?=) found in Subject and From headers.</summary>
    public static partial class EncodedWordDecoder {
        [GeneratedRegex(@"=\?([^?\s]+)\?([BbQq])\?([^?\s]*)\?=", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
        private static partial Regex EncodedWord();

        [GeneratedRegex(@"(?<=\?=)\s+(?==\?)", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
        private static partial Regex WhitespaceBetweenWords();

        public static string Decode(string value) {
            if (string.IsNullOrEmpty(value) || !value.Contains("=?", StringComparison.Ordinal)) {
                return value;
            }

            var joined = WhitespaceBetweenWords().Replace(value, string.Empty);
            return EncodedWord().Replace(joined, match => DecodeWord(match) ?? match.Value);
        }

        private static string? DecodeWord(Match match) {
            try {
                var encoding = ResolveCharset(match.Groups[1].Value);
                var bytes = char.ToUpperInvariant(match.Groups[2].Value[0]) == 'B'
                    ? Convert.FromBase64String(match.Groups[3].Value)
                    : DecodeQuotedPrintable(match.Groups[3].Value);
                return encoding.GetString(bytes);
            } catch (FormatException) {
                return null;
            }
        }

        private static Encoding ResolveCharset(string charset) {
            var name = charset.Split('*')[0].ToLowerInvariant();
            return name switch {
                "utf-8" or "utf8" => Encoding.UTF8,
                "us-ascii" or "ascii" => Encoding.ASCII,
                _ => Encoding.Latin1,
            };
        }

        private static byte[] DecodeQuotedPrintable(string text) {
            var output = new List<byte>(text.Length);
            for (var i = 0; i < text.Length; i++) {
                var c = text[i];
                if (c == '_') {
                    output.Add((byte)' ');
                } else if (c == '=' && i + 2 < text.Length + 0 && Uri.IsHexDigit(text[i + 1]) && Uri.IsHexDigit(text[i + 2])) {
                    output.Add(Convert.ToByte(text.Substring(i + 1, 2), 16));
                    i += 2;
                } else if (c == '=') {
                    throw new FormatException("Bad quoted-printable escape.");
                } else {
                    output.Add((byte)c);
                }
            }

            return [.. output];
        }
    }
}
