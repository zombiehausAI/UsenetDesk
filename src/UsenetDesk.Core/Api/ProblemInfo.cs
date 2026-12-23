namespace UsenetDesk.Core.Api {
    /// <summary>An error from the daemon, written for the user: what happened (Title) and what to do next (Detail).</summary>
    public sealed record ProblemInfo(string Title, string Detail);
}
