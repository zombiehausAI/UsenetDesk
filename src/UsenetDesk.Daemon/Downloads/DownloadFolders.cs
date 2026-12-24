using UsenetDesk.Core.Paths;
using UsenetDesk.Core.Settings;
using UsenetDesk.Downloads.Files;

namespace UsenetDesk.Daemon.Downloads {
    /// <summary>Where a download's pieces and results live. Unfinished work stays in the user folder; finished work goes to the downloads folder.</summary>
    public sealed class DownloadFolders {
        public const string DirectorySetting = "downloads.directory";
        private readonly UserFolder _folder;
        private readonly ISettingsStore _settings;

        public DownloadFolders(UserFolder folder, ISettingsStore settings) {
            _folder = folder;
            _settings = settings;
        }

        public string JobDirectory(Guid id) {
            return Path.Combine(_folder.IncompleteDirectory, id.ToString("N"));
        }

        public string NzbFile(Guid id) {
            return Path.Combine(JobDirectory(id), "job.nzb");
        }

        public string WorkDirectory(Guid id) {
            return Path.Combine(JobDirectory(id), "work");
        }

        public async Task<string> DownloadsRootAsync(CancellationToken cancellationToken) {
            var chosen = await _settings.GetAsync<string>(DirectorySetting, cancellationToken);
            return string.IsNullOrWhiteSpace(chosen) ? _folder.DownloadsDirectory : Path.GetFullPath(chosen);
        }

        /// <summary>A folder for one finished release that does not clash with an earlier one.</summary>
        public async Task<string> NewResultDirectoryAsync(string name, CancellationToken cancellationToken) {
            var root = await DownloadsRootAsync(cancellationToken);
            Directory.CreateDirectory(root);
            return SafeFileName.UniquePath(root, SafeFileName.Clean(name));
        }

        public bool IsInsideDownloads(string path, string root) {
            var full = Path.GetFullPath(path);
            return full.StartsWith(Path.GetFullPath(root).TrimEnd('/') + "/", StringComparison.Ordinal);
        }
    }
}
