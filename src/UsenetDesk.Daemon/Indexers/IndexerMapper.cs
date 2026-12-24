using UsenetDesk.Core.Api;
using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Daemon.Indexers {
    public static class IndexerMapper {
        public static IndexerDto ToDto(Indexer indexer) {
            return new IndexerDto(indexer.Id, indexer.Name, indexer.BaseUrl, !string.IsNullOrEmpty(indexer.ProtectedApiKey), indexer.Enabled, indexer.Priority, indexer.MinSecondsBetweenRequests);
        }

        public static void Apply(IndexerInput input, string address, Indexer indexer) {
            indexer.Name = input.Name.Trim();
            indexer.BaseUrl = address;
            indexer.Enabled = input.Enabled;
            indexer.Priority = input.Priority;
            indexer.MinSecondsBetweenRequests = input.MinSecondsBetweenRequests;
        }
    }
}
