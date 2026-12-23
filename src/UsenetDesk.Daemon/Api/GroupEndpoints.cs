using UsenetDesk.Core.Api;
using UsenetDesk.Core.Retention;
using UsenetDesk.Daemon.Groups;
using UsenetDesk.Daemon.Reading;

namespace UsenetDesk.Daemon.Api {
    public static class GroupEndpoints {
        public static void Map(IEndpointRouteBuilder routes) {
            routes.MapGet(ApiRoutes.Groups, (GroupService groups, CancellationToken ct) => groups.ListSubscribedAsync(ct));
            routes.MapPost(ApiRoutes.Subscribe, async (SubscribeRequest request, GroupService groups, CancellationToken ct) => Results.Ok(await groups.SubscribeAsync(request, ct)));
            routes.MapDelete(ApiRoutes.Groups + "/{id:guid}", async (Guid id, GroupService groups, CancellationToken ct) => {
                await groups.UnsubscribeAsync(id, ct);
                return Results.NoContent();
            });
            routes.MapPut(ApiRoutes.Groups + "/{id:guid}/retention", async (Guid id, RetentionPeriod? period, GroupService groups, CancellationToken ct) => {
                await groups.SetRetentionAsync(id, period, ct);
                return Results.NoContent();
            });
            routes.MapPost(ApiRoutes.Groups + "/{id:guid}/sync", (Guid id, SyncService sync, CancellationToken ct) => sync.SyncGroupAsync(id, ct));
            routes.MapGet(ApiRoutes.Groups + "/{id:guid}/threads", (Guid id, int? limit, ThreadService threads, CancellationToken ct) => threads.GetThreadsAsync(id, limit ?? 2000, ct));
        }
    }
}
