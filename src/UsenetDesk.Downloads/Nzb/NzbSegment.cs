namespace UsenetDesk.Downloads.Nzb {
    public sealed record NzbSegment(int Number, long Bytes, string MessageId);
}
