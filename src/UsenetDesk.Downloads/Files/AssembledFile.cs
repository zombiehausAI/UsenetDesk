namespace UsenetDesk.Downloads.Files {
    /// <summary>A finished file. MissingSegments above zero leaves zero-filled gaps for PAR2 to repair.</summary>
    public sealed record AssembledFile(string Path, string Name, int MissingSegments);
}
