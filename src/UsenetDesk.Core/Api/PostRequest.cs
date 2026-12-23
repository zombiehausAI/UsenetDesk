namespace UsenetDesk.Core.Api {
    /// <summary>Send a draft. ServerId chooses the server for this message; null uses the draft's or default posting server.</summary>
    public sealed record PostRequest(Guid? ServerId);
}
