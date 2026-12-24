using UsenetDesk.Core.Api;
using UsenetDesk.Core.Downloads;

namespace UsenetDesk.Daemon.Downloads {
    public static class DownloadMapper {
        public static DownloadDto ToDto(DownloadJob job) {
            return new DownloadDto(job.Id, job.Name, job.State, job.TotalBytes, job.DoneBytes, job.FailedSegments, job.Message, job.Unpack, job.CreatedAt, job.CompletedAt, job.ResultPath);
        }
    }
}
