namespace UsenetDesk.Downloads.Tools {
    public sealed class ArchiveExtractor {
        private readonly string? _executable;
        private readonly TimeSpan _timeout;

        public ArchiveExtractor(string? executable, TimeSpan timeout) {
            _executable = executable;
            _timeout = timeout;
        }

        public async Task<IReadOnlyList<ExtractionOutcome>> ExtractAllAsync(string directory, string destination, string? password, CancellationToken cancellationToken) {
            var results = new List<ExtractionOutcome>();
            foreach (var archive in ArchiveFinder.FirstVolumes(directory)) {
                results.Add(await ExtractAsync(archive, destination, password, cancellationToken));
            }

            return results;
        }

        public async Task<ExtractionOutcome> ExtractAsync(string archive, string destination, string? password, CancellationToken cancellationToken) {
            var name = Path.GetFileName(archive);
            if (_executable is null) {
                return new ExtractionOutcome(name, false, "7-Zip is not installed, so archives cannot be unpacked. On openSUSE: sudo zypper install 7zip", []);
            }

            var passwordArgument = string.IsNullOrEmpty(password) ? Array.Empty<string>() : ["-p" + password];
            var listing = await ExternalProcess.RunAsync(_executable, ["l", "-slt", .. passwordArgument, "--", archive], null, _timeout, cancellationToken);
            if (listing.TimedOut) {
                return new ExtractionOutcome(name, false, "Reading the archive took too long and was stopped.", []);
            }

            var entries = ArchiveListingParser.Parse(listing.Output);
            if (listing.ExitCode != 0 && entries.Count == 0) {
                return new ExtractionOutcome(name, false, Describe(listing.Output), []);
            }

            if (entries.Any(e => e.IsEncrypted) && string.IsNullOrEmpty(password)) {
                return new ExtractionOutcome(name, false, "This archive needs a password, and none came with the NZB.", []);
            }

            var refusal = ArchiveRules.Refusal(entries, new FileInfo(archive).Length, FreeSpace(destination));
            if (refusal is not null) {
                return new ExtractionOutcome(name, false, refusal, []);
            }

            Directory.CreateDirectory(destination, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var run = await ExternalProcess.RunAsync(_executable, ["x", "-y", "-bd", "-aou", "-o" + destination, .. passwordArgument, "--", archive], null, _timeout, cancellationToken);
            var files = ExtractionGuard.Secure(destination);
            if (run.TimedOut) {
                return new ExtractionOutcome(name, false, "Unpacking took too long and was stopped.", files);
            }

            return run.ExitCode == 0
                ? new ExtractionOutcome(name, true, $"Unpacked {files.Count} files.", files)
                : new ExtractionOutcome(name, false, Describe(run.Output), files);
        }

        private static long FreeSpace(string path) {
            var probe = path;
            while (!Directory.Exists(probe) && Path.GetDirectoryName(probe) is { } parent) {
                probe = parent;
            }

            return new DriveInfo(probe).AvailableFreeSpace;
        }

        private static string Describe(string output) {
            if (output.Contains("Wrong password", StringComparison.OrdinalIgnoreCase) || output.Contains("Cannot open encrypted", StringComparison.OrdinalIgnoreCase)) {
                return "The password for this archive is wrong or missing.";
            }

            if (output.Contains("Data Error", StringComparison.OrdinalIgnoreCase) || output.Contains("CRC Failed", StringComparison.OrdinalIgnoreCase)) {
                return "The archive is damaged. Repair with PAR2 may be needed, or some parts were not available.";
            }

            if (output.Contains("Unexpected end", StringComparison.OrdinalIgnoreCase) || output.Contains("Missing volume", StringComparison.OrdinalIgnoreCase)) {
                return "Part of the archive is missing, so it cannot be unpacked.";
            }

            return "The archive could not be unpacked. It may be damaged or in a format that is not supported.";
        }
    }
}
