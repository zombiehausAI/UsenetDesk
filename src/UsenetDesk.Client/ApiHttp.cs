using System.Net.Http.Json;
using UsenetDesk.Core.Api;

namespace UsenetDesk.Client {
    /// <summary>Shared request plumbing: JSON in and out, connection failures and API errors turned into friendly exceptions.</summary>
    internal sealed class ApiHttp {
        private readonly HttpClient _http;

        public ApiHttp(HttpClient http) {
            _http = http;
        }

        public Task<T> GetAsync<T>(string path, CancellationToken cancellationToken) {
            return SendAsync<T>(() => _http.GetAsync(path, cancellationToken), cancellationToken);
        }

        public Task<TResponse> PostAsync<TRequest, TResponse>(string path, TRequest body, CancellationToken cancellationToken) {
            return SendAsync<TResponse>(() => _http.PostAsJsonAsync(path, body, cancellationToken), cancellationToken);
        }

        public Task<TResponse> PutAsync<TRequest, TResponse>(string path, TRequest body, CancellationToken cancellationToken) {
            return SendAsync<TResponse>(() => _http.PutAsJsonAsync(path, body, cancellationToken), cancellationToken);
        }

        public Task SendNoContentAsync<TRequest>(HttpMethod method, string path, TRequest? body, CancellationToken cancellationToken) {
            return SendAsync<object?>(() => {
                var request = new HttpRequestMessage(method, path);
                if (body is not null) {
                    request.Content = JsonContent.Create(body);
                }

                return _http.SendAsync(request, cancellationToken);
            }, cancellationToken);
        }

        /// <summary>For binary answers: returns the successful response, or throws the daemon's own explanation.</summary>
        public async Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string path, CancellationToken cancellationToken) {
            var response = await RawAsync(() => _http.SendAsync(new HttpRequestMessage(method, path), cancellationToken), cancellationToken);
            if (!response.IsSuccessStatusCode) {
                using (response) {
                    ProblemInfo? problem = null;
                    try {
                        problem = await response.Content.ReadFromJsonAsync<ProblemInfo>(cancellationToken);
                    } catch (System.Text.Json.JsonException) {
                        // Not one of our answers.
                    }

                    throw new DaemonApiException(response.StatusCode, problem ?? new ProblemInfo("The request failed", $"The background service answered {(int)response.StatusCode}. Try again."));
                }
            }

            return response;
        }

        private static async Task<HttpResponseMessage> RawAsync(Func<Task<HttpResponseMessage>> call, CancellationToken cancellationToken) {
            try {
                return await call();
            } catch (HttpRequestException ex) {
                throw DaemonUnavailable(ex);
            } catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested) {
                throw new DaemonUnavailableException("The background service did not answer in time. Try again.", ex);
            }
        }

        private static async Task<T> SendAsync<T>(Func<Task<HttpResponseMessage>> call, CancellationToken cancellationToken) {
            using var response = await RawAsync(call, cancellationToken);
            if (!response.IsSuccessStatusCode) {
                ProblemInfo? problem = null;
                try {
                    problem = await response.Content.ReadFromJsonAsync<ProblemInfo>(cancellationToken);
                } catch (System.Text.Json.JsonException) {
                    // Not one of our answers; fall through to the generic message.
                }

                throw new DaemonApiException(response.StatusCode, problem ?? new ProblemInfo("The request failed", $"The background service answered {(int)response.StatusCode}. Try again."));
            }

            if (typeof(T) == typeof(object) || response.StatusCode == System.Net.HttpStatusCode.NoContent) {
                return default!;
            }

            return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
                ?? throw new DaemonUnavailableException("The background service sent an empty answer. Restart UsenetDesk.");
        }

        private static DaemonUnavailableException DaemonUnavailable(Exception inner) {
            return new DaemonUnavailableException("UsenetDesk's background service is not running. Start it with 'usenetdeskd', or reopen the app.", inner);
        }
    }
}
