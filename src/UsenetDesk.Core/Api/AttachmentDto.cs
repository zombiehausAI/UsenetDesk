namespace UsenetDesk.Core.Api {
    public sealed record AttachmentDto(int Index, string FileName, string ContentType, long Size, bool IsImage);
}
