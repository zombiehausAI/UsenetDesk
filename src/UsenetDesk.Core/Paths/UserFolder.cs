namespace UsenetDesk.Core.Paths {
    /// <summary>
    /// The single hidden folder (~/.usenetdesk) that holds everything the user owns:
    /// configuration, database, secrets, caches, logs and the daemon socket.
    /// </summary>
    public sealed class UserFolder {
        private const UnixFileMode PrivateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

        public UserFolder(string root) {
            ArgumentException.ThrowIfNullOrWhiteSpace(root);
            Root = Path.GetFullPath(root);
        }

        public string Root { get; }

        public string ConfigFile => Path.Combine(Root, "config.json");

        public string SecretsDirectory => Path.Combine(Root, "secrets");

        public string MasterKeyFile => Path.Combine(SecretsDirectory, "master.key");

        public string DatabaseDirectory => Path.Combine(Root, "db");

        public string DatabaseFile => Path.Combine(DatabaseDirectory, "usenetdesk.db");

        public string ThemesDirectory => Path.Combine(Root, "themes");

        public string CacheDirectory => Path.Combine(Root, "cache");

        public string DownloadsDirectory => Path.Combine(Root, "downloads");

        public string IncompleteDirectory => Path.Combine(Root, "incomplete");

        public string BackupsDirectory => Path.Combine(Root, "backups");

        public string LogsDirectory => Path.Combine(Root, "logs");

        public string RunDirectory => Path.Combine(Root, "run");

        public string SocketFile => Path.Combine(RunDirectory, "usenetdeskd.sock");

        public string LockFile => Path.Combine(RunDirectory, "usenetdeskd.lock");

        /// <summary>The default location: ~/.usenetdesk, or the folder named by USENETDESK_HOME (used by tests and scripts).</summary>
        public static UserFolder Default() {
            var overridePath = Environment.GetEnvironmentVariable("USENETDESK_HOME");
            if (!string.IsNullOrWhiteSpace(overridePath)) {
                return new UserFolder(overridePath);
            }

            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(home)) {
                throw new InvalidOperationException("Cannot find your home folder. Set USENETDESK_HOME to choose where UsenetDesk keeps its data.");
            }

            return new UserFolder(Path.Combine(home, ".usenetdesk"));
        }

        /// <summary>Creates the folder tree, every directory readable only by the user (mode 700).</summary>
        public void EnsureCreated() {
            string[] directories = [
                Root, SecretsDirectory, DatabaseDirectory, ThemesDirectory, CacheDirectory,
                DownloadsDirectory, IncompleteDirectory, BackupsDirectory, LogsDirectory, RunDirectory,
            ];

            foreach (var directory in directories) {
                Directory.CreateDirectory(directory, PrivateMode);
                File.SetUnixFileMode(directory, PrivateMode);
            }
        }
    }
}
