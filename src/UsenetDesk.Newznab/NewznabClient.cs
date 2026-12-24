using System.Net;
using System.Xml;
using System.Xml.Linq;
using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Newznab {
    public sealed class NewznabClient : ISearchProvider, IDisposable {
        private const int MaxResponseBytes = 20 * 1024 * 1024;
        private const int MaxNzbBytes = 64 * 1024 * 1024;
        private readonly HttpClient _http;
        private readonly string _apiKey;
        private readonly RequestSpacer _spacer;

        /// <param name="http">A client whose BaseAddress is the indexer's address. The caller owns it.</param>
        public NewznabClient(Guid id, string name, HttpClient http, string apiKey, RequestSpacer spacer) {
            Id = id;
            Name = name;
            _http = http;
            _apiKey = apiKey;
            _spacer = spacer;
        }

        public Guid Id { get; }

        public string Name { get; }

        public async Task<ProviderCapabilities> GetCapabilitiesAsync(CancellationToken cancellationToken) {
            return CapsParser.Parse(await GetXmlAsync(NewznabRequestBuilder.Capabilities(_apiKey), cancellationToken));
        }

        public async Task<IReadOnlyList<SearchResult>> SearchAsync(SearchQuery query, CancellationToken cancellationToken) {
            var document = await GetXmlAsync(NewznabRequestBuilder.Search(_apiKey, query), cancellationToken);
            return ResultsParser.Parse(document, Id, Name);
        }

        public async Task<byte[]> GetNzbAsync(string resultId, CancellationToken cancellationToken) {
            var bytes = await GetBytesAsync(NewznabRequestBuilder.Nzb(_apiKey, resultId), MaxNzbBytes, cancellationToken);
            var text = System.Text.Encoding.UTF8.GetString(bytes, 0, Math.Min(bytes.Length, 2048));
            if (!text.Contains("<nzb", StringComparison.OrdinalIgnoreCase)) {
                // An error answer is XML too; this turns "<error code=100>" into a sentence instead of a corrupt NZB.
                NewznabErrors.ThrowIfError(Parse(bytes));
                throw new IndexerException($"{Name} did not return an NZB file for that release.");
            }

            return bytes;
        }

        public void Dispose() {
            _spacer.Dispose();
        }

        private async Task<XDocument> GetXmlAsync(string path, CancellationToken cancellationToken) {
            return Parse(await GetBytesAsync(path, MaxResponseBytes, cancellationToken));
        }

        private XDocument Parse(byte[] bytes) {
            try {
                var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
                using var reader = XmlReader.Create(new MemoryStream(bytes), settings);
                return XDocument.Load(reader);
            } catch (XmlException) {
                throw new IndexerException($"{Name} answered with something that is not a Newznab reply. Check the address, and that the site is not showing a login or error page.");
            }
        }

        private async Task<byte[]> GetBytesAsync(string path, int limit, CancellationToken cancellationToken) {
            await _spacer.WaitAsync(cancellationToken);
            try {
                using var response = await _http.GetAsync(path, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (response.StatusCode == HttpStatusCode.TooManyRequests) {
                    throw new IndexerException($"{Name} says you are searching too fast. Wait a little and try again.");
                }

                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden) {
                    throw new IndexerException($"{Name} refused the API key. Check the key and that the account is still active.");
                }

                if (!response.IsSuccessStatusCode) {
                    throw new IndexerException($"{Name} answered with an error ({(int)response.StatusCode}). Try again later.");
                }

                if (response.Content.Headers.ContentLength > limit) {
                    throw new IndexerException($"{Name} sent a reply far larger than expected, so it was ignored.");
                }

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var buffer = new MemoryStream();
                var chunk = new byte[81920];
                int read;
                while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0) {
                    buffer.Write(chunk, 0, read);
                    if (buffer.Length > limit) {
                        throw new IndexerException($"{Name} sent a reply far larger than expected, so it was ignored.");
                    }
                }

                return buffer.ToArray();
            } catch (HttpRequestException) {
                // Not the original message: it can name the full address, which includes the API key.
                throw new IndexerException($"Could not reach {Name}. Check the address and your connection.");
            } catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested) {
                throw new IndexerException($"{Name} did not answer in time. Try again later.");
            }
        }
    }
}
