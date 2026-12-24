namespace UsenetDesk.Core.Api {
    public sealed record IndexerTestResult(bool Ok, string Message, bool SupportsTv, bool SupportsMovie, int CategoryCount);
}
