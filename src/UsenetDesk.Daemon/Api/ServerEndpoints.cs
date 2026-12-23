using UsenetDesk.Core.Api;
using UsenetDesk.Daemon.Groups;
using UsenetDesk.Daemon.Servers;

namespace UsenetDesk.Daemon.Api {
    public static class ServerEndpoints {
        public static void Map(IEndpointRouteBuilder routes) {
            routes.MapGet(ApiRoutes.Servers, (ServerService servers, CancellationToken ct) => servers.ListAsync(ct));
            routes.MapPost(ApiRoutes.Servers, async (ServerInput input, ServerService servers, CancellationToken ct) => Results.Ok(await servers.CreateAsync(input, ct)));
            routes.MapPost(ApiRoutes.TestServer, (ServerInput input, ServerService servers, CancellationToken ct) => servers.TestAsync(input, ct));
            routes.MapPut(ApiRoutes.Servers + "/{id:guid}", async (Guid id, ServerInput input, ServerService servers, CancellationToken ct) => Results.Ok(await servers.UpdateAsync(id, input, ct)));
            routes.MapDelete(ApiRoutes.Servers + "/{id:guid}", async (Guid id, ServerService servers, CancellationToken ct) => {
                await servers.DeleteAsync(id, ct);
                return Results.NoContent();
            });
            routes.MapPost(ApiRoutes.Servers + "/{id:guid}/test", (Guid id, ServerService servers, CancellationToken ct) => servers.TestSavedAsync(id, ct));
            routes.MapGet(ApiRoutes.Servers + "/{id:guid}/groups", (Guid id, string filter, GroupService groups, CancellationToken ct) => groups.BrowseAsync(id, filter, ct));
        }
    }
}
