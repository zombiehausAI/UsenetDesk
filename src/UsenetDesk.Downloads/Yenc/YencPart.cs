namespace UsenetDesk.Downloads.Yenc {
    /// <summary>One decoded article. Begin is the 0-based position of Data inside the finished file.</summary>
    public sealed record YencPart(string Name, long TotalSize, int Part, int TotalParts, long Begin, byte[] Data);
}
