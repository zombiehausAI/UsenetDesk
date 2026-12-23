using UsenetDesk.Core.Servers;

namespace UsenetDesk.Core.Api {
    /// <summary>A server as shown to front ends. The password is never sent back; HasPassword says whether one is saved.</summary>
    public sealed record ServerDto(
        Guid Id,
        string Name,
        string Host,
        int Port,
        bool UseTls,
        string Username,
        bool HasPassword,
        int Priority,
        int MaxConnections,
        int ReservedReadConnections,
        bool FillOnly,
        bool Enabled,
        PostingMode PostingMode,
        PostingCapability PostingCapability,
        string PostingReport,
        bool CanPost);
}
