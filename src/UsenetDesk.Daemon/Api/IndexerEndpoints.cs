using UsenetDesk.Core.Api;
using UsenetDesk.Core.Indexers;
using UsenetDesk.Daemon.Indexers;

namespace UsenetDesk.Daemon.Api {
    public static class IndexerEndpoints {
        public static void Map(IEndpointRouteBuilder routes) {
            routes.MapGet(ApiRoutes.Indexers, (IndexerService indexers, CancellationToken ct) => indexers.ListAsync(ct));
            routes.MapPost(ApiRoutes.Indexers, async (IndexerInput input, IndexerService indexers, CancellationToken ct) => Results.Ok(await indexers.CreateAsync(input, ct)));
            routes.MapPost(ApiRoutes.Indexers + "/test", (IndexerInput input, IndexerService indexers, CancellationToken ct) => indexers.TestAsync(input, ct));
            routes.MapPut(ApiRoutes.Indexers + "/{id:guid}", async (Guid id, IndexerInput input, IndexerService indexers, CancellationToken ct) => Results.Ok(await indexers.UpdateAsync(id, input, ct)));
            routes.MapDelete(ApiRoutes.Indexers + "/{id:guid}", async (Guid id, IndexerService indexers, CancellationToken ct) => {
                await indexers.DeleteAsync(id, ct);
                return Results.NoContent();
            });
            routes.MapPost(ApiRoutes.Indexers + "/{id:guid}/test", (Guid id, IndexerService indexers, CancellationToken ct) => indexers.TestSavedAsync(id, ct));
            routes.MapPost(ApiRoutes.ReleaseSearch, (SearchQuery query, ReleaseSearchService search, CancellationToken ct) => search.SearchAsync(query, ct));
        }
    }
}
