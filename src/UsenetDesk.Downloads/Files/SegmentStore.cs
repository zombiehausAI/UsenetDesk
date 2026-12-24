using UsenetDesk.Downloads.Yenc;

namespace UsenetDesk.Downloads.Files {
    /// <summary>
    /// Keeps each decoded article in its own small file until its whole file can be assembled. That makes resuming trivial:
    /// whatever segment files exist are done. Writes go to a temporary name first, so a crash never leaves a half-written segment.
    /// </summary>
    public sealed class SegmentStore {
        private const int HeaderBytes = 16;
        private readonly string _directory;

        public SegmentStore(string directory) {
            _directory = directory;
            Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        public bool Has(int fileIndex, int number) {
            return File.Exists(PathFor(fileIndex, number));
        }

        public async Task SaveAsync(int fileIndex, int number, YencPart part, CancellationToken cancellationToken) {
            var path = PathFor(fileIndex, number);
            var temporary = path + ".tmp";
            await using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous)) {
                var header = new byte[HeaderBytes];
                BitConverter.TryWriteBytes(header.AsSpan(0, 8), part.Begin);
                BitConverter.TryWriteBytes(header.AsSpan(8, 8), part.TotalSize);
                await stream.WriteAsync(header, cancellationToken);
                await stream.WriteAsync(part.Data, cancellationToken);
            }

            File.SetUnixFileMode(temporary, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            File.Move(temporary, path, overwrite: true);
            var nameFile = NamePath(fileIndex);
            if (!File.Exists(nameFile) && part.Name.Length > 0) {
                await File.WriteAllTextAsync(nameFile, part.Name, cancellationToken);
            }
        }

        public string? NameFromHeader(int fileIndex) {
            var path = NamePath(fileIndex);
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        /// <summary>Reads a stored segment: where it goes in the file, the file's full size, and the data.</summary>
        public async Task<(long Begin, long TotalSize, byte[] Data)> LoadAsync(int fileIndex, int number, CancellationToken cancellationToken) {
            var bytes = await File.ReadAllBytesAsync(PathFor(fileIndex, number), cancellationToken);
            return (BitConverter.ToInt64(bytes, 0), BitConverter.ToInt64(bytes, 8), bytes[HeaderBytes..]);
        }

        public void Remove(int fileIndex, IEnumerable<int> numbers) {
            foreach (var number in numbers) {
                File.Delete(PathFor(fileIndex, number));
            }

            File.Delete(NamePath(fileIndex));
        }

        private string PathFor(int fileIndex, int number) {
            return Path.Combine(_directory, $"f{fileIndex}-{number}.seg");
        }

        private string NamePath(int fileIndex) {
            return Path.Combine(_directory, $"f{fileIndex}.name");
        }
    }
}
