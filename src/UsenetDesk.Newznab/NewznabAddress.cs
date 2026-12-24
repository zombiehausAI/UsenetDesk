namespace UsenetDesk.Newznab {
    /// <summary>Cleans up what a user types as an indexer address. The API key travels in the URL, so plain http is refused except on this computer.</summary>
    public static class NewznabAddress {
        public static bool TryNormalize(string? input, out string baseUrl, out string problem) {
            baseUrl = string.Empty;
            problem = string.Empty;
            var text = (input ?? string.Empty).Trim();
            if (text.Length == 0) {
                problem = "Enter the indexer's address, for example https://indexer.example.";
                return false;
            }

            if (!text.Contains("://", StringComparison.Ordinal)) {
                text = "https://" + text;
            }

            if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http") || uri.Host.Length == 0) {
                problem = "That does not look like a web address.";
                return false;
            }

            if (uri.Scheme == "http" && !uri.IsLoopback) {
                problem = "Use an https address. Your API key would otherwise be sent where anyone on the network can read it.";
                return false;
            }

            var path = uri.AbsolutePath.TrimEnd('/');
            if (path.EndsWith("/api", StringComparison.OrdinalIgnoreCase)) {
                path = path[..^4];
            }

            baseUrl = $"{uri.Scheme}://{uri.Authority}{path}";
            return true;
        }
    }
}
