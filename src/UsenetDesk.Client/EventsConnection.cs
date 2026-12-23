using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using UsenetDesk.Core.Api;

namespace UsenetDesk.Client {
    /// <summary>Live events from the daemon (SignalR over the Unix socket). Reconnects automatically.</summary>
    public sealed class EventsConnection : IAsyncDisposable {
        private readonly HubConnection _connection;

        public EventsConnection(DaemonClient client) {
            _connection = new HubConnectionBuilder()
                .WithUrl(new Uri("http://usenetdesk.local" + ApiRoutes.EventsHub), options => {
                    options.HttpMessageHandlerFactory = _ => client.CreateHandler();
                    options.Transports = HttpTransportType.ServerSentEvents | HttpTransportType.LongPolling;
                })
                .WithAutomaticReconnect()
                .Build();
            _connection.On<DaemonStatus>(EventNames.StatusChanged, status => StatusChanged?.Invoke(status));
        }

        public event Action<DaemonStatus>? StatusChanged;

        public async Task StartAsync(CancellationToken cancellationToken) {
            try {
                await _connection.StartAsync(cancellationToken);
            } catch (HttpRequestException ex) {
                throw new DaemonUnavailableException("Could not connect for live updates because the background service is not running.", ex);
            }
        }

        public ValueTask DisposeAsync() {
            return _connection.DisposeAsync();
        }
    }
}
