using Microsoft.AspNetCore.SignalR;

namespace UsenetDesk.Daemon.Hubs {
    /// <summary>Clients connect here to receive pushed events. The daemon publishes through IHubContext.</summary>
    public sealed class EventsHub : Hub {
    }
}
