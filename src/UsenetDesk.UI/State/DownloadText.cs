using UsenetDesk.Core.Api;
using UsenetDesk.Core.Downloads;

namespace UsenetDesk.UI.State {
    /// <summary>The words and numbers the queue shows for a download.</summary>
    public static class DownloadText {
        public static bool IsFinished(DownloadDto job) {
            return job.State is DownloadState.Completed or DownloadState.Failed;
        }

        public static int Percent(DownloadDto job) {
            if (job.State is DownloadState.Completed or DownloadState.Verifying or DownloadState.Unpacking or DownloadState.Finishing) {
                return 100;
            }

            return job.TotalBytes <= 0 ? 0 : (int)Math.Clamp(job.DoneBytes * 100 / job.TotalBytes, 0, 100);
        }

        public static string Tag(DownloadDto job) {
            return job.State switch {
                DownloadState.Queued => "Queued",
                DownloadState.Downloading => "Downloading",
                DownloadState.Verifying => "Verifying",
                DownloadState.Unpacking => "Unpacking",
                DownloadState.Finishing => "Finishing",
                DownloadState.Paused => "Paused",
                DownloadState.Completed => "Done",
                _ => "Failed",
            };
        }

        /// <summary>The style of the tag and bar: empty, good, warn, bad or paused.</summary>
        public static string Tone(DownloadDto job) {
            return job.State switch {
                DownloadState.Completed => "good",
                DownloadState.Failed => "bad",
                DownloadState.Verifying or DownloadState.Unpacking or DownloadState.Finishing => "warn",
                DownloadState.Paused => "paused",
                _ => string.Empty,
            };
        }

        public static string Status(DownloadDto job, DateTimeOffset now) {
            var total = ByteSize.Format(job.TotalBytes);
            var progress = $"{ByteSize.Format(job.DoneBytes)} of {total} · {Percent(job)}%";
            return job.State switch {
                DownloadState.Queued => $"Waiting · {total}",
                DownloadState.Downloading => $"Downloading · {progress}",
                DownloadState.Verifying => $"Repairing with PAR2 · {total}",
                DownloadState.Unpacking => $"Unpacking · {total}",
                DownloadState.Finishing => $"Moving into place · {total}",
                DownloadState.Paused => $"Paused · {progress}",
                DownloadState.Completed => $"Completed {When(job.CompletedAt, now)} · {total}",
                _ => $"Failed · {total}",
            };
        }

        private static string When(DateTimeOffset? at, DateTimeOffset now) {
            if (at is not { } time) {
                return string.Empty;
            }

            var local = time.ToLocalTime();
            var today = now.ToLocalTime().Date;
            if (local.Date == today) {
                return "today";
            }

            return local.Date == today.AddDays(-1) ? "yesterday" : local.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
