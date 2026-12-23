using System.Globalization;
using System.Text.RegularExpressions;

namespace UsenetDesk.Nntp.Parsing {
    /// <summary>Parses the Date header leniently: Usenet dates come with comments, odd zones and missing weekdays.</summary>
    public static partial class DateHeaderParser {
        [GeneratedRegex(@"\([^)]*\)", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
        private static partial Regex Comment();

        [GeneratedRegex(@"\s(UT|GMT|UTC|Z)$", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
        private static partial Regex NamedUtc();

        [GeneratedRegex(@"\s(EST|EDT|CST|CDT|MST|MDT|PST|PDT)$", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
        private static partial Regex UsZone();

        public static bool TryParse(string? value, out DateTimeOffset date) {
            date = default;
            if (string.IsNullOrWhiteSpace(value)) {
                return false;
            }

            var cleaned = Comment().Replace(value, string.Empty).Trim();
            cleaned = NamedUtc().Replace(cleaned, " +0000");
            cleaned = UsZone().Replace(cleaned, match => match.Groups[1].Value.ToUpperInvariant() switch {
                "EST" => " -0500",
                "EDT" => " -0400",
                "CST" => " -0600",
                "CDT" => " -0500",
                "MST" => " -0700",
                "MDT" => " -0600",
                "PST" => " -0800",
                _ => " -0700",
            });

            return DateTimeOffset.TryParse(cleaned, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out date);
        }
    }
}
