namespace UsenetDesk.Downloads.Nzb {
    public sealed record NzbFile(string Subject, string Poster, DateTimeOffset Date, IReadOnlyList<string> Groups, IReadOnlyList<NzbSegment> Segments) {
        public long TotalBytes => Segments.Sum(segment => segment.Bytes);
    }
}
