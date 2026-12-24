using UsenetDesk.Downloads.Files;
using UsenetDesk.Nntp.Fetching;

namespace UsenetDesk.Downloads.Engine {
    /// <summary>Runs one release from NZB to finished files. Stopping it (cancelling) keeps the pieces, so running it again resumes.</summary>
    public sealed class ReleaseDownloader {
        private readonly SegmentDownloader _segments;
        private readonly ReleaseFinisher _finisher;

        public ReleaseDownloader(ArticleFetcher fetcher, int concurrency, ReleaseFinisher finisher) {
            _segments = new SegmentDownloader(fetcher, concurrency);
            _finisher = finisher;
        }

        public async Task<DownloadSummary> RunAsync(DownloadPlan plan, IProgress<DownloadProgress> progress, CancellationToken cancellationToken) {
            var total = plan.Nzb.TotalBytes;
            var free = FreeSpace(plan.WorkDirectory);
            if (total + (256L * 1024 * 1024) > free) {
                return new DownloadSummary(false, "There is not enough free disk space for this download.", 0, Tools.Par2Outcome.NotNeeded, [], []);
            }

            Directory.CreateDirectory(plan.WorkDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var store = new SegmentStore(Path.Combine(plan.WorkDirectory, "segments"));
            var filesDirectory = Path.Combine(plan.WorkDirectory, "files");
            long done = 0;
            var (files, failed) = await _segments.RunAsync(plan.Nzb, store, filesDirectory, (bytes, failures) => {
                var current = Interlocked.Add(ref done, bytes);
                progress.Report(new DownloadProgress(DownloadStage.Downloading, current, total, failures, string.Empty));
            }, cancellationToken);

            if (files.Count == 0 || failed == plan.Nzb.SegmentCount) {
                return new DownloadSummary(false, "None of this release is available on your servers. It may be too old or removed.", failed, Tools.Par2Outcome.NotNeeded, [], []);
            }

            var summary = await _finisher.FinishAsync(plan, filesDirectory, failed, (stage, message) => progress.Report(new DownloadProgress(stage, total, total, failed, message)), cancellationToken);
            if (summary.Success) {
                Directory.Delete(plan.WorkDirectory, recursive: true);
            }

            return summary;
        }

        private static long FreeSpace(string path) {
            var probe = path;
            while (!Directory.Exists(probe) && Path.GetDirectoryName(probe) is { } parent) {
                probe = parent;
            }

            return new DriveInfo(probe).AvailableFreeSpace;
        }
    }
}
