using System.Text.RegularExpressions;

namespace UsenetDesk.Daemon.Groups {
    public static partial class GroupNameRules {
        [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9.+_\-]{0,254}$", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
        private static partial Regex Valid();

        [GeneratedRegex(@"^[A-Za-z0-9.+_\-*?\[\]!,]{1,255}$", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
        private static partial Regex ValidPattern();

        public static void RequireName(string name) {
            if (!Valid().IsMatch(name)) {
                throw new ArgumentException("That is not a valid newsgroup name. Names look like alt.test or comp.lang.c.");
            }
        }

        public static void RequirePattern(string pattern) {
            if (!ValidPattern().IsMatch(pattern)) {
                throw new ArgumentException("Search with letters, digits, dots and * only, for example alt.binaries.*");
            }
        }
    }
}
