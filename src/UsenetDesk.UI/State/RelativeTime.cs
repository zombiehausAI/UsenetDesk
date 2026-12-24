using System.Globalization;

namespace UsenetDesk.UI.State {
    public static class RelativeTime {
        /// <summary>"3 days ago", "yesterday"; older than about a year falls back to the date.</summary>
        public static string Format(DateTimeOffset then, DateTimeOffset now) {
            var span = now - then;
            if (span < TimeSpan.Zero || span < TimeSpan.FromMinutes(1)) {
                return "just now";
            }

            return span switch {
                { TotalHours: < 1 } => Plural((int)span.TotalMinutes, "minute"),
                { TotalDays: < 1 } => Plural((int)span.TotalHours, "hour"),
                { TotalDays: < 2 } => "yesterday",
                { TotalDays: < 14 } => Plural((int)span.TotalDays, "day"),
                { TotalDays: < 60 } => Plural((int)(span.TotalDays / 7), "week"),
                { TotalDays: < 365 } => Plural((int)(span.TotalDays / 30), "month"),
                _ => then.ToLocalTime().ToString("d MMM yyyy", CultureInfo.InvariantCulture),
            };
        }

        private static string Plural(int count, string unit) {
            return string.Create(CultureInfo.InvariantCulture, $"{count} {unit}{(count == 1 ? string.Empty : "s")} ago");
        }
    }
}
