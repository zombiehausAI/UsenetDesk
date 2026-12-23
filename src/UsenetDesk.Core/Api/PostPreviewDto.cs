namespace UsenetDesk.Core.Api {
    /// <summary>What would be sent, through which server, and anything the user should know first.</summary>
    public sealed record PostPreviewDto(string ArticleText, Guid? ServerId, string ServerName, IReadOnlyList<PostCheckDto> Checks, bool CanSend);
}
