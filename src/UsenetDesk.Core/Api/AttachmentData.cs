namespace UsenetDesk.Core.Api {
    /// <summary>A decoded attachment. ContentType comes from the file's contents, not from what the message claimed.</summary>
    public sealed record AttachmentData(string FileName, string ContentType, byte[] Data);
}
