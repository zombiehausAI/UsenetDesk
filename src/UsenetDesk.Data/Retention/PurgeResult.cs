namespace UsenetDesk.Data.Retention {
    public sealed record PurgeResult(int ArticlesRemoved, int LocationsRemoved);
}
