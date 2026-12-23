using UsenetDesk.Core.Api;
using UsenetDesk.Core.Search;
using UsenetDesk.Core.Text;
using UsenetDesk.Daemon.Reading;
using UsenetDesk.Data.Queries;

namespace UsenetDesk.Daemon.Api {
    public static class ReaderEndpoints {
        public static void Map(IEndpointRouteBuilder routes) {
            routes.MapGet("/api/articles/{id:guid}", (Guid id, ArticleContentService content, CancellationToken ct) => content.GetAsync(id, ct));
            routes.MapGet("/api/articles/{id:guid}/attachments/{index:int}", async (Guid id, int index, ArticleContentService content, HttpContext http, CancellationToken ct) => {
                var attachment = await content.GetAttachmentAsync(id, index, ct);
                http.Response.Headers["X-Content-Type-Options"] = "nosniff";
                http.Response.Headers["X-Attachment-Name"] = Uri.EscapeDataString(attachment.FileName);
                return Results.File(attachment.Data, attachment.ContentType);
            });
            routes.MapPost(ApiRoutes.MarkRead, async (MarkReadRequest request, ArticleQueries queries, CancellationToken ct) => {
                await queries.SetReadAsync(request.ArticleIds, request.Read, ct);
                return Results.NoContent();
            });
            routes.MapGet(ApiRoutes.Search, async (string q, int? limit, IArticleSearch search, CancellationToken ct) => {
                var found = await search.SearchAsync(q, limit ?? 100, ct);
                return found.Select(article => article with { Subject = TextSanitizer.ForSingleLine(article.Subject), From = TextSanitizer.ForSingleLine(article.From) });
            });
        }
    }
}
