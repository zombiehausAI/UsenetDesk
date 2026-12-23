namespace UsenetDesk.Core.Articles {
    public sealed record IngestResult(int NewArticles, int NewLocations, int SkippedOld);
}
