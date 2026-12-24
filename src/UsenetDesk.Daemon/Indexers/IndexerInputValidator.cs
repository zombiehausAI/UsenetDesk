using UsenetDesk.Core.Api;
using UsenetDesk.Newznab;

namespace UsenetDesk.Daemon.Indexers {
    public static class IndexerInputValidator {
        /// <summary>Checks the input and returns the cleaned-up address.</summary>
        public static string Validate(IndexerInput input) {
            if (string.IsNullOrWhiteSpace(input.Name)) {
                throw new ArgumentException("Give the indexer a name.");
            }

            if (!NewznabAddress.TryNormalize(input.BaseUrl, out var address, out var problem)) {
                throw new ArgumentException(problem);
            }

            if (input.MinSecondsBetweenRequests is < 0 or > 3600) {
                throw new ArgumentException("The pause between requests must be between 0 and 3600 seconds.");
            }

            return address;
        }
    }
}
