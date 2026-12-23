namespace UsenetDesk.Core.Api {
    /// <summary>What the user can edit in a draft. The Message-ID and kind are fixed when the draft is created.</summary>
    public sealed record DraftInput(string Newsgroups, string Subject, string Body, Guid? IdentityId, Guid? ServerId);
}
