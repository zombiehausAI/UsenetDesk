using UsenetDesk.Downloads.Tools;

namespace UsenetDesk.Downloads.Engine {
    public sealed record DownloadSummary(
        bool Success,
        string Message,
        int FailedSegments,
        Par2Outcome Par2,
        IReadOnlyList<ExtractionOutcome> Extractions,
        IReadOnlyList<string> Files);
}
