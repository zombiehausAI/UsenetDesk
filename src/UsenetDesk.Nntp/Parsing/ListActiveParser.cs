using System.Globalization;
using UsenetDesk.Core.Groups;

namespace UsenetDesk.Nntp.Parsing {
    /// <summary>Parses LIST ACTIVE lines: "name high low status".</summary>
    public static class ListActiveParser {
        public static PostingStatus StatusFrom(char flag) {
            return flag switch {
                'y' => PostingStatus.Allowed,
                'n' => PostingStatus.NotAllowed,
                'm' => PostingStatus.Moderated,
                _ => PostingStatus.Unknown,
            };
        }

        public static IReadOnlyList<GroupInfo> ParseBlock(string block) {
            var groups = new List<GroupInfo>();
            foreach (var line in block.Split('\n', StringSplitOptions.RemoveEmptyEntries)) {
                var parts = line.TrimEnd('\r').Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 4 &&
                    long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var high) &&
                    long.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var low)) {
                    groups.Add(new GroupInfo(parts[0], low, high, StatusFrom(parts[3][0])));
                }
            }

            return groups;
        }
    }
}
