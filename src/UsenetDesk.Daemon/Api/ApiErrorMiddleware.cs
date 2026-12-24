using UsenetDesk.Core.Api;
using UsenetDesk.Core.Indexers;
using UsenetDesk.Downloads.Nzb;
using UsenetDesk.Core.Secrets;
using UsenetDesk.Nntp.Errors;

namespace UsenetDesk.Daemon.Api {
    /// <summary>Turns exceptions into short, plain-language answers (a title and what to do next). Internal detail goes to the log only.</summary>
    public sealed partial class ApiErrorMiddleware {
        private readonly RequestDelegate _next;
        private readonly ILogger<ApiErrorMiddleware> _logger;

        public ApiErrorMiddleware(RequestDelegate next, ILogger<ApiErrorMiddleware> logger) {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context) {
            try {
                await _next(context);
            } catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) {
                // The client went away; nothing to answer.
            } catch (Exception ex) {
                var (status, problem) = Describe(ex);
                if (status >= 500) {
                    LogFailure(_logger, ex, context.Request.Path);
                }

                context.Response.StatusCode = status;
                await context.Response.WriteAsJsonAsync(problem);
            }
        }

        [LoggerMessage(Level = LogLevel.Error, Message = "Request {Path} failed")]
        private static partial void LogFailure(ILogger logger, Exception exception, PathString path);

        private static (int Status, ProblemInfo Problem) Describe(Exception ex) {
            return ex switch {
                SecretException => (StatusCodes.Status423Locked, new ProblemInfo("Secrets are locked", ex.Message)),
                ArgumentException => (StatusCodes.Status400BadRequest, new ProblemInfo("Please check what you entered", ex.Message)),
                KeyNotFoundException => (StatusCodes.Status404NotFound, new ProblemInfo("Not found", ex.Message)),
                InvalidOperationException => (StatusCodes.Status409Conflict, new ProblemInfo("That cannot be done right now", ex.Message)),
                NzbException => (StatusCodes.Status400BadRequest, new ProblemInfo("That NZB cannot be used", ex.Message)),
                IndexerException => (StatusCodes.Status502BadGateway, new ProblemInfo("The indexer had a problem", ex.Message)),
                NntpException => (StatusCodes.Status502BadGateway, new ProblemInfo("The news server had a problem", ex.Message)),
                _ => (StatusCodes.Status500InternalServerError, new ProblemInfo("Something went wrong", "UsenetDesk hit an unexpected problem. Try again; if it keeps happening, check the log in ~/.usenetdesk/logs.")),
            };
        }
    }
}
