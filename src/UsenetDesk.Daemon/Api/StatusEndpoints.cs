using Microsoft.AspNetCore.SignalR;
using UsenetDesk.Core.Api;
using UsenetDesk.Daemon.Hubs;
using UsenetDesk.Daemon.Secrets;

namespace UsenetDesk.Daemon.Api {
    public static class StatusEndpoints {
        public static void Map(IEndpointRouteBuilder routes) {
            routes.MapGet(ApiRoutes.Status, (StatusService status) => status.Current());

            routes.MapPost(ApiRoutes.UnlockSecrets, async (UnlockRequest request, SecretVault vault, StatusService status, IHubContext<EventsHub> events) => {
                if (string.IsNullOrEmpty(request.Passphrase) || !vault.TryUnlock(request.Passphrase)) {
                    return Results.Problem(
                        title: "The passphrase is wrong",
                        detail: "Check the passphrase and try again. Your saved passwords stay locked until it is entered.",
                        statusCode: StatusCodes.Status403Forbidden);
                }

                var current = status.Current();
                await events.Clients.All.SendAsync(EventNames.StatusChanged, current);
                return Results.Ok(current);
            });
        }
    }
}
