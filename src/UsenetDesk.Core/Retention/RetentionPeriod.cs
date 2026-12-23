namespace UsenetDesk.Core.Retention {
    /// <summary>How long to keep headers, as the user states it: a number of days, weeks, months or years.</summary>
    public sealed record RetentionPeriod(int Amount, RetentionUnit Unit) {
        public const int MaxAmount = 10000;

        /// <summary>The default for new installs: 30 days.</summary>
        public static RetentionPeriod Default { get; } = new(30, RetentionUnit.Days);

        /// <summary>Articles older than the returned moment are outside the period.</summary>
        public DateTimeOffset CutoffFrom(DateTimeOffset now) {
            Validate();
            var utc = now.ToUniversalTime();
            try {
                return Unit switch {
                    RetentionUnit.Days => utc.AddDays(-Amount),
                    RetentionUnit.Weeks => utc.AddDays(-7.0 * Amount),
                    RetentionUnit.Months => utc.AddMonths(-Amount),
                    RetentionUnit.Years => utc.AddYears(-Amount),
                    _ => throw new InvalidOperationException("Unknown retention unit."),
                };
            } catch (ArgumentOutOfRangeException) {
                return DateTimeOffset.MinValue;
            }
        }

        public void Validate() {
            if (Amount is < 1 or > MaxAmount) {
                throw new ArgumentOutOfRangeException(nameof(Amount), $"Retention must be between 1 and {MaxAmount}.");
            }
        }

        public override string ToString() {
            var unit = Unit.ToString().ToLowerInvariant();
            return Amount == 1 ? $"1 {unit[..^1]}" : $"{Amount} {unit}";
        }
    }
}
