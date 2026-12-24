using UsenetDesk.Downloads.Nzb;

namespace UsenetDesk.Downloads.Engine {
    /// <summary>
    /// WorkDirectory holds unfinished pieces and survives a restart. CompleteDirectory is where the finished release goes;
    /// it must be a folder just for this release.
    /// </summary>
    public sealed record DownloadPlan(NzbDocument Nzb, string WorkDirectory, string CompleteDirectory, string? Password, bool Unpack, bool DeleteArchivesAfterUnpack);
}
