using System.Globalization;
using System.Text;

namespace UsenetDesk.Downloads.Yenc {
    public static class YencDecoder {
        private const long MaxFileSize = 256L * 1024 * 1024 * 1024;
        private const long MaxPartSize = 64L * 1024 * 1024;

        /// <summary>Decodes an article body. Anything inconsistent (wrong length, failed checksum) is an error, so a bad part is fetched again or repaired by PAR2 instead of silently corrupting the file.</summary>
        public static YencPart Decode(byte[] body) {
            var lines = SplitLines(body);
            var index = 0;
            while (index < lines.Count && !StartsWith(body, lines[index], "=ybegin ")) {
                index++;
            }

            if (index >= lines.Count) {
                throw new YencException("The article is not yEnc encoded.");
            }

            var begin = ParseFields(Text(body, lines[index++]), "name");
            var size = Number(begin, "size", 0, MaxFileSize);
            var part = begin.ContainsKey("part") ? (int)Number(begin, "part", 1, int.MaxValue) : 0;
            var total = begin.ContainsKey("total") ? (int)Number(begin, "total", 1, int.MaxValue) : (part > 0 ? 0 : 1);
            long start = 0;
            long? end = null;
            if (part > 0) {
                if (index >= lines.Count || !StartsWith(body, lines[index], "=ypart ")) {
                    throw new YencException("A part of a multi-part file has no part header.");
                }

                var partFields = ParseFields(Text(body, lines[index++]), null);
                start = Number(partFields, "begin", 1, MaxFileSize) - 1;
                end = Number(partFields, "end", 1, MaxFileSize);
                if (end <= start || end > size) {
                    throw new YencException("The part's position does not fit inside the file.");
                }
            }

            var decoded = DecodeData(body, lines, ref index, end is null ? size : end.Value - start);
            var trailer = index < lines.Count && StartsWith(body, lines[index], "=yend") ? ParseFields(Text(body, lines[index]), null) : throw new YencException("The article ends before the yEnc trailer, so it is incomplete.");
            var expected = end is null ? size : end.Value - start;
            if (decoded.Length != expected) {
                throw new YencException("The decoded length does not match what the article announced, so it is damaged.");
            }

            VerifyChecksum(decoded, trailer, part > 0);
            return new YencPart(begin.GetValueOrDefault("name", string.Empty), size, part == 0 ? 1 : part, total, start, decoded);
        }

        private static void VerifyChecksum(byte[] data, Dictionary<string, string> trailer, bool multipart) {
            var key = multipart ? "pcrc32" : (trailer.ContainsKey("crc32") ? "crc32" : "pcrc32");
            if (trailer.TryGetValue(key, out var text) && uint.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var expected)
                && Crc32.Compute(data) != expected) {
                throw new YencException("The checksum does not match, so this part is damaged.");
            }
        }

        private static byte[] DecodeData(byte[] body, List<(int Start, int End)> lines, ref int index, long expected) {
            if (expected > MaxPartSize * 64) {
                throw new YencException("The announced size is unreasonable.");
            }

            using var output = new MemoryStream((int)Math.Min(expected, MaxPartSize));
            for (; index < lines.Count && !StartsWith(body, lines[index], "=yend"); index++) {
                var (from, to) = lines[index];
                for (var i = from; i < to; i++) {
                    var c = body[i];
                    if (c == (byte)'=' && i + 1 < to) {
                        c = (byte)(body[++i] - 64);
                    }

                    output.WriteByte((byte)(c - 42));
                }

                if (output.Length > expected + 1) {
                    throw new YencException("More data than announced, so the article is damaged.");
                }
            }

            return output.ToArray();
        }

        private static List<(int Start, int End)> SplitLines(byte[] body) {
            var lines = new List<(int, int)>();
            var start = 0;
            for (var i = 0; i <= body.Length; i++) {
                if (i == body.Length || body[i] == (byte)'\n') {
                    var end = i > start && body[i - 1] == (byte)'\r' ? i - 1 : i;
                    if (end > start || i < body.Length) {
                        lines.Add((start, end));
                    }

                    start = i + 1;
                }
            }

            return lines;
        }

        private static bool StartsWith(byte[] body, (int Start, int End) line, string prefix) {
            return line.End - line.Start >= prefix.Length && Encoding.ASCII.GetString(body, line.Start, prefix.Length).StartsWith(prefix, StringComparison.Ordinal);
        }

        private static string Text(byte[] body, (int Start, int End) line) {
            return Encoding.UTF8.GetString(body, line.Start, line.End - line.Start);
        }

        private static long Number(Dictionary<string, string> fields, string name, long min, long max) {
            if (fields.TryGetValue(name, out var text) && long.TryParse(text, CultureInfo.InvariantCulture, out var value) && value >= min && value <= max) {
                return value;
            }

            throw new YencException($"The yEnc header has a missing or invalid \"{name}\" value.");
        }

        /// <summary>Reads key=value pairs. A "rest of line" key (name) may contain spaces and must come last.</summary>
        private static Dictionary<string, string> ParseFields(string line, string? restKey) {
            var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var rest = restKey is null ? -1 : line.IndexOf(" " + restKey + "=", StringComparison.OrdinalIgnoreCase);
            var head = rest >= 0 ? line[..rest] : line;
            if (rest >= 0) {
                fields[restKey!] = line[(rest + restKey!.Length + 2)..].Trim();
            }

            foreach (var token in head.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1)) {
                var equals = token.IndexOf('=', StringComparison.Ordinal);
                if (equals > 0) {
                    fields[token[..equals]] = token[(equals + 1)..];
                }
            }

            return fields;
        }
    }
}
