namespace UsenetDesk.Daemon.Hosting {
    /// <summary>Holds an exclusive lock on a file for the life of the process, so only one daemon runs per user.</summary>
    public sealed class SingleInstanceLock : IDisposable {
        private readonly FileStream _stream;

        private SingleInstanceLock(FileStream stream) {
            _stream = stream;
        }

        /// <summary>Returns the lock, or null if another daemon already holds it.</summary>
        public static SingleInstanceLock? TryAcquire(string path) {
            try {
                var stream = new FileStream(path, new FileStreamOptions {
                    Mode = FileMode.OpenOrCreate,
                    Access = FileAccess.ReadWrite,
                    Share = FileShare.None,
                    UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite,
                });
                return new SingleInstanceLock(stream);
            } catch (IOException) {
                return null;
            }
        }

        public void Dispose() {
            _stream.Dispose();
        }
    }
}
