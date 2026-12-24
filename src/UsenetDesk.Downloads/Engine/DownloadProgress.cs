namespace UsenetDesk.Downloads.Engine {
    public sealed record DownloadProgress(DownloadStage Stage, long BytesDone, long BytesTotal, int FailedSegments, string Message);
}
