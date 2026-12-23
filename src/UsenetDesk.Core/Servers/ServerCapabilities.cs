namespace UsenetDesk.Core.Servers {
    /// <summary>What a server said about itself after connecting and signing in.</summary>
    public sealed record ServerCapabilities(int GreetingCode, string Greeting, bool CapabilitiesKnown, bool AdvertisesPost, bool AdvertisesOver, IReadOnlyList<string> Raw) {
        /// <summary>
        /// RFC 3977: the greeting is 200 when posting is allowed and 201 when prohibited. If CAPABILITIES is
        /// available it must list POST for posting to be allowed; if it is not, the greeting decides.
        /// </summary>
        public PostingCapability Posting {
            get {
                if (GreetingCode == 201) {
                    return PostingCapability.Prohibited;
                }

                if (CapabilitiesKnown) {
                    return AdvertisesPost ? PostingCapability.Allowed : PostingCapability.Prohibited;
                }

                return GreetingCode == 200 ? PostingCapability.Allowed : PostingCapability.Unknown;
            }
        }

        /// <summary>The server's own words, for the settings screen.</summary>
        public string PostingReport => GreetingCode == 201
            ? $"The server says posting is not allowed ({GreetingCode} {Greeting})."
            : CapabilitiesKnown && !AdvertisesPost
                ? "The server does not offer posting on this account (no POST capability)."
                : $"{GreetingCode} {Greeting}";
    }
}
