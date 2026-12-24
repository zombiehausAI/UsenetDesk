using System.Text.RegularExpressions;

namespace UsenetDesk.Downloads.Files {
    public static partial class SubjectParser {
        [GeneratedRegex("\"([^\"]{1,255})\"", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
        private static partial Regex Quoted();

        [GeneratedRegex(@"(?:^|[\s\[\]-])([\w][\w .\-()\[\]]{0,200}\.[A-Za-z0-9]{2,5})\s+(?:\(\d+/\d+\)\s*)?yEnc", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
        private static partial Regex BeforeYenc();

        /// <summary>The file name a poster put in the subject, or null. The yEnc header's name is more reliable and replaces this once the first part is downloaded.</summary>
        public static string? FileName(string subject) {
            var quoted = Quoted().Match(subject);
            if (quoted.Success) {
                return SafeFileName.Clean(quoted.Groups[1].Value);
            }

            var plain = BeforeYenc().Match(subject);
            return plain.Success ? SafeFileName.Clean(plain.Groups[1].Value) : null;
        }
    }
}
