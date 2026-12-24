namespace UsenetDesk.Core.Api {
    /// <summary>An NZB file's bytes. Name and Password are optional; the NZB's own title and password are used when they are missing.</summary>
    public sealed record AddDownloadRequest(byte[] Nzb, string? Name, string? Password, bool Unpack = true);
}
