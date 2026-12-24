using UsenetDesk.Downloads.Nzb;

namespace UsenetDesk.Downloads.Files {
    public static class FileAssembler {
        /// <summary>Joins the stored segments of one file in place and removes them. The name from the yEnc header wins over the subject's.</summary>
        public static async Task<AssembledFile> AssembleAsync(SegmentStore store, int fileIndex, NzbFile file, string directory, CancellationToken cancellationToken) {
            var name = SafeFileName.Clean(store.NameFromHeader(fileIndex) ?? SubjectParser.FileName(file.Subject) ?? $"file-{fileIndex + 1}");
            var path = SafeFileName.UniquePath(directory, name);
            var missing = 0;
            await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous)) {
                foreach (var segment in file.Segments) {
                    if (!store.Has(fileIndex, segment.Number)) {
                        missing++;
                        continue;
                    }

                    var (begin, totalSize, data) = await store.LoadAsync(fileIndex, segment.Number, cancellationToken);
                    if (begin < 0 || begin + data.Length > totalSize) {
                        missing++;
                        continue;
                    }

                    output.Position = begin;
                    await output.WriteAsync(data, cancellationToken);
                    if (output.Length < totalSize) {
                        output.SetLength(totalSize);
                    }
                }
            }

            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            store.Remove(fileIndex, file.Segments.Select(segment => segment.Number));
            return new AssembledFile(path, Path.GetFileName(path), missing);
        }
    }
}
