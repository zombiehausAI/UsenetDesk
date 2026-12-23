using System.Net.Sockets;

namespace UsenetDesk.Client {
    /// <summary>An HTTP handler that connects to the daemon's Unix socket instead of a TCP port.</summary>
    public static class UnixSocketHandler {
        public static SocketsHttpHandler Create(string socketPath) {
            return new SocketsHttpHandler {
                ConnectCallback = async (_, cancellationToken) => {
                    var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
                    try {
                        await socket.ConnectAsync(new UnixDomainSocketEndPoint(socketPath), cancellationToken);
                        return new NetworkStream(socket, ownsSocket: true);
                    } catch {
                        socket.Dispose();
                        throw;
                    }
                },
            };
        }
    }
}
