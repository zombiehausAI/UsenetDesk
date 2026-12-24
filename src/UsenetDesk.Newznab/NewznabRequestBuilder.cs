using System.Globalization;
using System.Text;
using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Newznab {
    /// <summary>Builds the query part of API calls. The key is added here and nowhere else, so it cannot end up in a message by accident.</summary>
    public static class NewznabRequestBuilder {
        public static string Capabilities(string apiKey) {
            return Build("caps", apiKey, []);
        }

        public static string Nzb(string apiKey, string resultId) {
            return Build("get", apiKey, [("id", resultId)]);
        }

        public static string Search(string apiKey, SearchQuery query) {
            var parameters = new List<(string, string)>();
            if (query.Text.Length > 0) {
                parameters.Add(("q", query.Text));
            }

            if (query.Categories is { Count: > 0 }) {
                parameters.Add(("cat", string.Join(',', query.Categories.Select(c => c.ToString(CultureInfo.InvariantCulture)))));
            }

            parameters.Add(("limit", Math.Clamp(query.Limit, 1, 500).ToString(CultureInfo.InvariantCulture)));
            if (query.Kind == SearchKind.Tv) {
                AddIfSet(parameters, "season", query.Season);
                AddIfSet(parameters, "ep", query.Episode);
                AddIfSet(parameters, "tvdbid", Digits(query.TvdbId));
                AddIfSet(parameters, "imdbid", Digits(query.ImdbId));
            } else if (query.Kind == SearchKind.Movie) {
                AddIfSet(parameters, "imdbid", Digits(query.ImdbId));
            }

            var function = query.Kind switch {
                SearchKind.Tv => "tvsearch",
                SearchKind.Movie => "movie",
                _ => "search",
            };
            return Build(function, apiKey, parameters);
        }

        private static void AddIfSet(List<(string, string)> parameters, string name, int? value) {
            if (value is { } number) {
                parameters.Add((name, number.ToString(CultureInfo.InvariantCulture)));
            }
        }

        private static void AddIfSet(List<(string, string)> parameters, string name, string? value) {
            if (!string.IsNullOrEmpty(value)) {
                parameters.Add((name, value));
            }
        }

        /// <summary>Indexers want "1234567", not "tt1234567".</summary>
        private static string? Digits(string? id) {
            var digits = new string((id ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
            return digits.Length == 0 ? null : digits;
        }

        private static string Build(string function, string apiKey, IEnumerable<(string Name, string Value)> parameters) {
            var text = new StringBuilder("/api?t=").Append(function);
            foreach (var (name, value) in parameters) {
                text.Append('&').Append(name).Append('=').Append(Uri.EscapeDataString(value));
            }

            return text.Append("&apikey=").Append(Uri.EscapeDataString(apiKey)).ToString();
        }
    }
}
