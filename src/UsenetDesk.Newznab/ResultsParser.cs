using System.Globalization;
using System.Xml.Linq;
using UsenetDesk.Core.Indexers;
using UsenetDesk.Core.Text;

namespace UsenetDesk.Newznab {
    public static class ResultsParser {
        private static readonly XNamespace Attr = "http://www.newznab.com/DTD/2010/feeds/attributes/";

        /// <summary>Reads an RSS answer. Items without a title or an id are skipped rather than failing the whole search.</summary>
        public static IReadOnlyList<SearchResult> Parse(XDocument document, Guid indexerId, string indexerName) {
            NewznabErrors.ThrowIfError(document);
            var results = new List<SearchResult>();
            foreach (var item in document.Descendants("item")) {
                var attributes = ReadAttributes(item);
                var title = TextSanitizer.ForSingleLine((string?)item.Element("title"));
                var id = Value(attributes, "guid") ?? ((string?)item.Element("guid"))?.Trim();
                if (title.Length == 0 || string.IsNullOrEmpty(id)) {
                    continue;
                }

                results.Add(new SearchResult(
                    indexerId,
                    indexerName,
                    LastSegment(id),
                    title,
                    Size(item, attributes),
                    Date(item, attributes),
                    TextSanitizer.ForSingleLine(Value(attributes, "poster")),
                    TextSanitizer.ForSingleLine(Value(attributes, "group")),
                    TextSanitizer.ForSingleLine(Category(item, attributes)),
                    int.TryParse(Value(attributes, "grabs"), CultureInfo.InvariantCulture, out var grabs) ? grabs : 0));
            }

            return results;
        }

        private static Dictionary<string, List<string>> ReadAttributes(XElement item) {
            var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var attribute in item.Elements(Attr + "attr")) {
                var name = (string?)attribute.Attribute("name");
                var value = (string?)attribute.Attribute("value");
                if (name is not null && value is not null) {
                    if (!map.TryGetValue(name, out var values)) {
                        values = [];
                        map[name] = values;
                    }

                    values.Add(value);
                }
            }

            return map;
        }

        private static string? Value(Dictionary<string, List<string>> attributes, string name) {
            return attributes.TryGetValue(name, out var values) ? values[0] : null;
        }

        /// <summary>Some indexers put a full URL in the guid. Only the last piece identifies the release, and a URL could carry a key.</summary>
        private static string LastSegment(string id) {
            var trimmed = id.Trim().TrimEnd('/');
            var slash = trimmed.LastIndexOf('/');
            var segment = slash >= 0 ? trimmed[(slash + 1)..] : trimmed;
            var query = segment.IndexOf('?', StringComparison.Ordinal);
            return query >= 0 ? segment[..query] : segment;
        }

        private static long Size(XElement item, Dictionary<string, List<string>> attributes) {
            if (long.TryParse(Value(attributes, "size"), CultureInfo.InvariantCulture, out var size)) {
                return Math.Max(0, size);
            }

            return long.TryParse((string?)item.Element("enclosure")?.Attribute("length"), CultureInfo.InvariantCulture, out var length) ? Math.Max(0, length) : 0;
        }

        private static DateTimeOffset Date(XElement item, Dictionary<string, List<string>> attributes) {
            foreach (var text in new[] { Value(attributes, "usenetdate"), (string?)item.Element("pubDate") }) {
                if (text is not null && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date)) {
                    return date.ToUniversalTime();
                }
            }

            return DateTimeOffset.UnixEpoch;
        }

        private static string Category(XElement item, Dictionary<string, List<string>> attributes) {
            return (string?)item.Element("category") ?? Value(attributes, "category") ?? string.Empty;
        }
    }
}
