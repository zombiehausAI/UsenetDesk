namespace UsenetDesk.Downloads.Nzb {
    public sealed record NzbDocument(IReadOnlyDictionary<string, string> Meta, IReadOnlyList<NzbFile> Files) {
        public long TotalBytes => Files.Sum(file => file.TotalBytes);

        public int SegmentCount => Files.Sum(file => file.Segments.Count);
    }
}
