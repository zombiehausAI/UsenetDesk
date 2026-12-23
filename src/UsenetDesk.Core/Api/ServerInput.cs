using UsenetDesk.Core.Servers;

namespace UsenetDesk.Core.Api {
    /// <summary>Settings for adding or changing a server. A null Password keeps the saved one; an empty one clears it.</summary>
    public sealed record ServerInput(
        string Name,
        string Host,
        int Port,
        bool UseTls,
        string Username,
        string? Password,
        int Priority,
        int MaxConnections,
        int ReservedReadConnections,
        bool FillOnly,
        bool Enabled,
        PostingMode PostingMode);
}
