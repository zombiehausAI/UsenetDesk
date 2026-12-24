namespace UsenetDesk.Downloads.Tools {
    public sealed class Par2Runner {
        private readonly string? _executable;
        private readonly TimeSpan _timeout;

        public Par2Runner(string? executable, TimeSpan timeout) {
            _executable = executable;
            _timeout = timeout;
        }

        /// <summary>The recovery set to give PAR2: the plain index file (not a "volNN+NN" volume), which lists every file to check.</summary>
        public static string? FindIndex(string directory) {
            var all = Directory.GetFiles(directory, "*.par2").Where(f => !f.EndsWith(".junk", StringComparison.Ordinal)).ToList();
            return all.Where(f => !Path.GetFileName(f).Contains(".vol", StringComparison.OrdinalIgnoreCase)).OrderBy(f => f.Length).FirstOrDefault()
                ?? all.OrderBy(f => f.Length).FirstOrDefault();
        }

        /// <summary>Checks the files against the recovery data and repairs them if needed and possible. Only files inside the folder are touched.</summary>
        public async Task<(Par2Outcome Outcome, string Detail)> VerifyAndRepairAsync(string directory, CancellationToken cancellationToken) {
            var index = FindIndex(directory);
            if (index is null) {
                return (Par2Outcome.NotNeeded, "No PAR2 files in this download.");
            }

            if (_executable is null) {
                return (Par2Outcome.ToolMissing, "PAR2 is not installed, so the files could not be checked or repaired. On openSUSE: sudo zypper install par2cmdline");
            }

            var verify = await ExternalProcess.RunAsync(_executable, ["v", "-q", "--", Path.GetFileName(index)], directory, _timeout, cancellationToken);
            if (verify.TimedOut) {
                return (Par2Outcome.TimedOut, "Checking the files took too long and was stopped.");
            }

            if (verify.ExitCode == 0) {
                return (Par2Outcome.Verified, "All files are complete and correct.");
            }

            var repair = await ExternalProcess.RunAsync(_executable, ["r", "-q", "--", Path.GetFileName(index)], directory, _timeout, cancellationToken);
            if (repair.TimedOut) {
                return (Par2Outcome.TimedOut, "Repairing the files took too long and was stopped.");
            }

            return repair.ExitCode == 0
                ? (Par2Outcome.Repaired, "Some parts were missing or damaged and have been repaired.")
                : (Par2Outcome.CannotRepair, "The download is too damaged to repair. There are not enough recovery blocks.");
        }
    }
}
