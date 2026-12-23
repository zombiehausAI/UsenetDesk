using UsenetDesk.Core.Servers;

namespace UsenetDesk.Core.Api {
    /// <summary>The answer to "Test connection". Message is plain language for the user.</summary>
    public sealed record ConnectionTestResult(bool Ok, string Message, PostingCapability PostingCapability, string PostingReport);
}
