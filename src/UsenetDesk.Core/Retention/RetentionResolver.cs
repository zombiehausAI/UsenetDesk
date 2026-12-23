using UsenetDesk.Core.Groups;

namespace UsenetDesk.Core.Retention {
    /// <summary>Picks the period that applies to a group: its own override, else the global default.</summary>
    public static class RetentionResolver {
        public static RetentionPeriod For(Newsgroup group, RetentionPeriod globalDefault) {
            ArgumentNullException.ThrowIfNull(group);
            return group.Retention ?? globalDefault;
        }

        public static DateTimeOffset CutoffFor(Newsgroup group, RetentionPeriod globalDefault, DateTimeOffset now) {
            return For(group, globalDefault).CutoffFrom(now);
        }
    }
}
