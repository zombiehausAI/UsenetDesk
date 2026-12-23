namespace UsenetDesk.Core.Groups {
    /// <summary>A group as a server reports it: article number range and posting status.</summary>
    public sealed record GroupInfo(string Name, long Low, long High, PostingStatus Status);
}
