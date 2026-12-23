using UsenetDesk.Core.Api;
using UsenetDesk.Core.Servers;

namespace UsenetDesk.Daemon.Servers {
    public static class ServerMapper {
        public static ServerDto ToDto(Server server) {
            return new ServerDto(
                server.Id, server.Name, server.Host, server.Port, server.UseTls, server.Username, !string.IsNullOrEmpty(server.ProtectedPassword),
                server.Priority, server.MaxConnections, server.ReservedReadConnections, server.FillOnly, server.Enabled,
                server.PostingMode, server.PostingCapability, server.PostingReport, server.CanPost);
        }

        public static void Apply(ServerInput input, Server server) {
            server.Name = input.Name.Trim();
            server.Host = input.Host.Trim();
            server.Port = input.Port;
            server.UseTls = input.UseTls;
            server.Username = input.Username.Trim();
            server.Priority = input.Priority;
            server.MaxConnections = input.MaxConnections;
            server.ReservedReadConnections = input.ReservedReadConnections;
            server.FillOnly = input.FillOnly;
            server.Enabled = input.Enabled;
            server.PostingMode = input.PostingMode;
        }
    }
}
