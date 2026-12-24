using System.Text;
using UsenetDesk.Downloads.Yenc;

namespace UsenetDesk.Downloads.Tests {
    /// <summary>Builds yEnc articles for tests, escaping the characters the format requires.</summary>
    internal static class YencEncoder {
        public static byte[] Encode(byte[] data, string name, long totalSize = -1, int part = 0, int totalParts = 1, long begin = 0, bool corruptCrc = false) {
            var output = new MemoryStream();
            var size = totalSize < 0 ? data.Length : totalSize;
            Write(output, part == 0 ? $"=ybegin line=128 size={size} name={name}\r\n" : $"=ybegin part={part} total={totalParts} line=128 size={size} name={name}\r\n");
            if (part > 0) {
                Write(output, $"=ypart begin={begin + 1} end={begin + data.Length}\r\n");
            }

            var column = 0;
            foreach (var b in data) {
                var encoded = (byte)(b + 42);
                if (encoded is 0 or 10 or 13 or 61) {
                    output.WriteByte((byte)'=');
                    output.WriteByte((byte)(encoded + 64));
                    column += 2;
                } else {
                    output.WriteByte(encoded);
                    column++;
                }

                if (column >= 128) {
                    Write(output, "\r\n");
                    column = 0;
                }
            }

            var crc = Crc32.Compute(data) ^ (corruptCrc ? 1u : 0u);
            Write(output, part == 0 ? $"\r\n=yend size={data.Length} crc32={crc:x8}\r\n" : $"\r\n=yend size={data.Length} part={part} pcrc32={crc:x8}\r\n");
            return output.ToArray();
        }

        private static void Write(MemoryStream stream, string text) {
            stream.Write(Encoding.ASCII.GetBytes(text));
        }
    }
}
