using UsenetDesk.Downloads.Files;
using UsenetDesk.Downloads.Tools;

namespace UsenetDesk.Downloads.Engine {
    /// <summary>After downloading: check and repair, unpack, tidy up, and move the result into the finished folder.</summary>
    public sealed class ReleaseFinisher {
        private readonly Par2Runner _par2;
        private readonly ArchiveExtractor _extractor;

        public ReleaseFinisher(Par2Runner par2, ArchiveExtractor extractor) {
            _par2 = par2;
            _extractor = extractor;
        }

        public async Task<DownloadSummary> FinishAsync(DownloadPlan plan, string filesDirectory, int failedSegments, Action<DownloadStage, string> report, CancellationToken cancellationToken) {
            report(DownloadStage.Verifying, "Checking the files…");
            var (par2, par2Message) = await _par2.VerifyAndRepairAsync(filesDirectory, cancellationToken);
            if (par2 is Par2Outcome.CannotRepair or Par2Outcome.TimedOut) {
                return Failure(par2Message, failedSegments, par2);
            }

            if (failedSegments > 0 && par2 is Par2Outcome.NotNeeded or Par2Outcome.ToolMissing) {
                return Failure($"{failedSegments} parts were not available on any of your servers, and there is no way to repair them.", failedSegments, par2);
            }

            var extractions = new List<ExtractionOutcome>();
            if (plan.Unpack) {
                report(DownloadStage.Unpacking, "Unpacking…");
                extractions.AddRange(await _extractor.ExtractAllAsync(filesDirectory, Path.Combine(plan.WorkDirectory, "unpacked"), plan.Password, cancellationToken));
                if (extractions.Any(e => !e.Success)) {
                    return new DownloadSummary(false, extractions.First(e => !e.Success).Message, failedSegments, par2, extractions, []);
                }
            }

            report(DownloadStage.Finishing, "Moving files into place…");
            var files = MoveIntoPlace(plan, filesDirectory, extractions);
            return new DownloadSummary(true, extractions.Count > 0 ? $"Done. Unpacked {extractions.Sum(e => e.Files.Count)} files." : "Done.", failedSegments, par2, extractions, files);
        }

        private static DownloadSummary Failure(string message, int failed, Par2Outcome par2) {
            return new DownloadSummary(false, message, failed, par2, [], []);
        }

        private static List<string> MoveIntoPlace(DownloadPlan plan, string filesDirectory, List<ExtractionOutcome> extractions) {
            Directory.CreateDirectory(plan.CompleteDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var unpacked = extractions.Count > 0;
            var archives = unpacked && plan.DeleteArchivesAfterUnpack ? ArchiveFinder.AllVolumes(filesDirectory).ToHashSet() : [];
            var moved = new List<string>();
            foreach (var path in Directory.GetFiles(filesDirectory)) {
                var name = Path.GetFileName(path);
                if (archives.Contains(path) || (unpacked && plan.DeleteArchivesAfterUnpack && name.EndsWith(".par2", StringComparison.OrdinalIgnoreCase))) {
                    continue;
                }

                var target = SafeFileName.UniquePath(plan.CompleteDirectory, name);
                File.Move(path, target);
                moved.Add(target);
            }

            var unpackedRoot = Path.Combine(plan.WorkDirectory, "unpacked");
            if (Directory.Exists(unpackedRoot)) {
                foreach (var path in Directory.GetFiles(unpackedRoot, "*", SearchOption.AllDirectories)) {
                    var relative = Path.GetRelativePath(unpackedRoot, path);
                    var target = SafeFileName.UniquePath(Path.Combine(plan.CompleteDirectory, Path.GetDirectoryName(relative) ?? string.Empty), Path.GetFileName(relative));
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                    File.Move(path, target);
                    moved.Add(target);
                }
            }

            return moved;
        }
    }
}
