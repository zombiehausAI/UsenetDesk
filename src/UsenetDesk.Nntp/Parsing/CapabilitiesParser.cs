using UsenetDesk.Core.Servers;

namespace UsenetDesk.Nntp.Parsing {
    public static class CapabilitiesParser {
        public static ServerCapabilities Parse(int greetingCode, string greeting, string block) {
            var lines = block.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r')).ToList();
            var names = lines.Select(line => line.Split(' ')[0].ToUpperInvariant()).ToHashSet();
            return new ServerCapabilities(greetingCode, greeting, CapabilitiesKnown: true, names.Contains("POST"), names.Contains("OVER"), lines);
        }

        /// <summary>Used when the server does not implement CAPABILITIES (older servers): only the greeting is known.</summary>
        public static ServerCapabilities Unavailable(int greetingCode, string greeting) {
            return new ServerCapabilities(greetingCode, greeting, CapabilitiesKnown: false, AdvertisesPost: false, AdvertisesOver: false, []);
        }
    }
}
