using System.Xml.Linq;
using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Newznab {
    public static class NewznabErrors {
        /// <summary>Throws a readable exception if the document is an indexer error answer.</summary>
        public static void ThrowIfError(XDocument document) {
            if (document.Root is { Name.LocalName: "error" } error) {
                var code = (int?)error.Attribute("code") ?? 0;
                var description = (string?)error.Attribute("description") ?? string.Empty;
                throw new IndexerException(Describe(code, description));
            }
        }

        public static string Describe(int code, string description) {
            return code switch {
                100 or 101 or 102 => "The indexer refused the API key. Check the key and that the account is still active.",
                103 => "The indexer says this account is not allowed to use the API.",
                200 or 201 or 202 => $"The indexer rejected the request: {Clean(description)}",
                429 or 500 => "The indexer says the API request limit has been reached. Wait before searching again.",
                300 or 301 or 302 or 303 => $"The indexer could not find that: {Clean(description)}",
                _ => $"The indexer reported an error ({code}): {Clean(description)}",
            };
        }

        private static string Clean(string text) {
            return string.IsNullOrWhiteSpace(text) ? "no details given" : UsenetDesk.Core.Text.TextSanitizer.ForSingleLine(text);
        }
    }
}
