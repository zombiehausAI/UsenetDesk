using UsenetDesk.Core.Downloads;

namespace UsenetDesk.Core.Api {
    public sealed record DownloadDto(
        Guid Id,
        string Name,
        DownloadState State,
        long TotalBytes,
        long DoneBytes,
        int FailedSegments,
        string Message,
        bool Unpack,
        DateTimeOffset CreatedAt,
        DateTimeOffset? CompletedAt,
        string ResultPath);
}
