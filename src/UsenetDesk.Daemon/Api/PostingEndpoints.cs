using UsenetDesk.Core.Api;
using UsenetDesk.Daemon.Posting;

namespace UsenetDesk.Daemon.Api {
    public static class PostingEndpoints {
        public static void Map(IEndpointRouteBuilder routes) {
            routes.MapGet(ApiRoutes.Identities, (IdentityService identities, CancellationToken ct) => identities.ListAsync(ct));
            routes.MapPost(ApiRoutes.Identities, async (IdentityInput input, IdentityService identities, CancellationToken ct) => Results.Ok(await identities.CreateAsync(input, ct)));
            routes.MapPut(ApiRoutes.Identities + "/{id:guid}", async (Guid id, IdentityInput input, IdentityService identities, CancellationToken ct) => Results.Ok(await identities.UpdateAsync(id, input, ct)));
            routes.MapDelete(ApiRoutes.Identities + "/{id:guid}", async (Guid id, IdentityService identities, CancellationToken ct) => {
                await identities.DeleteAsync(id, ct);
                return Results.NoContent();
            });

            routes.MapGet(ApiRoutes.Drafts, (DraftService drafts, CancellationToken ct) => drafts.ListAsync(ct));
            routes.MapGet(ApiRoutes.Drafts + "/{id:guid}", (Guid id, DraftService drafts, CancellationToken ct) => drafts.GetAsync(id, ct));
            routes.MapPut(ApiRoutes.Drafts + "/{id:guid}", (Guid id, DraftInput input, DraftService drafts, CancellationToken ct) => drafts.SaveAsync(id, input, ct));
            routes.MapDelete(ApiRoutes.Drafts + "/{id:guid}", async (Guid id, DraftService drafts, CancellationToken ct) => {
                await drafts.DeleteAsync(id, ct);
                return Results.NoContent();
            });

            routes.MapPost(ApiRoutes.ComposeNew, (ComposeNewRequest request, ComposeService compose, CancellationToken ct) => compose.NewPostAsync(request.GroupId, ct));
            routes.MapPost(ApiRoutes.ComposeReply, (ComposeReplyRequest request, ComposeService compose, CancellationToken ct) => compose.ReplyAsync(request.ArticleId, ct));
            routes.MapGet(ApiRoutes.Drafts + "/{id:guid}/preview", (Guid id, Guid? serverId, PostingService posting, CancellationToken ct) => posting.PreviewAsync(id, serverId, ct));
            routes.MapPost(ApiRoutes.Drafts + "/{id:guid}/send", (Guid id, PostRequest request, PostingService posting, CancellationToken ct) => posting.SendAsync(id, request.ServerId, ct));
        }
    }
}
