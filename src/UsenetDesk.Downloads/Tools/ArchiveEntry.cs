namespace UsenetDesk.Downloads.Tools {
    public sealed record ArchiveEntry(string Path, long Size, bool IsSymlink, bool IsEncrypted, bool IsDirectory);
}
