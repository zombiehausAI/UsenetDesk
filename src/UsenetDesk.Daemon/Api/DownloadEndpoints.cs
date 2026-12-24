using UsenetDesk.Core.Api;
using UsenetDesk.Daemon.Downloads;

namespace UsenetDesk.Daemon.Api {
    public static class DownloadEndpoints {
        public static void Map(IEndpointRouteBuilder routes) {
            routes.MapGet(ApiRoutes.Downloads, (DownloadQueueService queue, CancellationToken ct) => queue.ListAsync(ct));
            routes.MapPost(ApiRoutes.Downloads, async (AddDownloadRequest request, DownloadQueueService queue, CancellationToken ct) => Results.Ok(await queue.AddAsync(request, ct)));
            routes.MapPost(ApiRoutes.Downloads + "/from-indexer", async (AddIndexerDownloadRequest request, DownloadQueueService queue, CancellationToken ct) => Results.Ok(await queue.AddFromIndexerAsync(request, ct)));
            routes.MapPost(ApiRoutes.Downloads + "/{id:guid}/pause", async (Guid id, DownloadQueueService queue, CancellationToken ct) => {
                await queue.PauseAsync(id, ct);
                return Results.NoContent();
            });
            routes.MapPost(ApiRoutes.Downloads + "/{id:guid}/resume", async (Guid id, DownloadQueueService queue, CancellationToken ct) => {
                await queue.ResumeAsync(id, ct);
                return Results.NoContent();
            });
            routes.MapDelete(ApiRoutes.Downloads + "/{id:guid}", async (Guid id, bool? deleteFiles, DownloadQueueService queue, CancellationToken ct) => {
                await queue.RemoveAsync(id, deleteFiles ?? false, ct);
                return Results.NoContent();
            });
        }
    }
}
