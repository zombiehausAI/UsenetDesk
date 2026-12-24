using System.Xml.Linq;
using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Newznab {
    public static class CapsParser {
        private const int DefaultMax = 100;

        public static ProviderCapabilities Parse(XDocument document) {
            NewznabErrors.ThrowIfError(document);
            var root = document.Root;
            if (root is not { Name.LocalName: "caps" }) {
                throw new IndexerException("That address answered, but not like a Newznab indexer. Check the address.");
            }

            var searching = root.Element("searching");
            var max = (int?)root.Element("limits")?.Attribute("max") ?? DefaultMax;
            return new ProviderCapabilities(
                (string?)root.Element("server")?.Attribute("title") ?? string.Empty,
                Available(searching, "search"),
                Available(searching, "tv-search"),
                Available(searching, "movie-search"),
                max > 0 ? max : DefaultMax,
                Categories(root.Element("categories")));
        }

        private static bool Available(XElement? searching, string name) {
            return string.Equals((string?)searching?.Element(name)?.Attribute("available"), "yes", StringComparison.OrdinalIgnoreCase);
        }

        private static List<IndexerCategory> Categories(XElement? element) {
            var list = new List<IndexerCategory>();
            foreach (var category in element?.Elements("category") ?? []) {
                if ((int?)category.Attribute("id") is { } id) {
                    list.Add(new IndexerCategory(id, (string?)category.Attribute("name") ?? string.Empty, null));
                    foreach (var sub in category.Elements("subcat")) {
                        if ((int?)sub.Attribute("id") is { } subId) {
                            list.Add(new IndexerCategory(subId, (string?)sub.Attribute("name") ?? string.Empty, id));
                        }
                    }
                }
            }

            return list;
        }
    }
}
