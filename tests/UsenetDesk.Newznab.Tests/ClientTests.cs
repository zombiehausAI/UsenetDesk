using System.Net;
using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Newznab.Tests {
    public class ClientTests {
        private static (NewznabClient Client, StubHandler Handler) Make(Func<HttpRequestMessage, HttpResponseMessage> respond, string key = "SECRETKEY") {
            var handler = new StubHandler(respond);
            var http = new HttpClient(handler) { BaseAddress = new Uri("https://indexer.example") };
            return (new NewznabClient(Guid.NewGuid(), "Example", http, key, new RequestSpacer(TimeSpan.Zero, TimeProvider.System)), handler);
        }

        private static HttpResponseMessage Ok(string body) {
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };
        }

        [Fact]
        public async Task SearchSendsTheKeyAndParsesResults() {
            var (client, handler) = Make(_ => Ok(Fixture.Text("search.xml")));
            var results = await client.SearchAsync(new SearchQuery("show"), CancellationToken.None);
            Assert.Equal(3, results.Count);
            Assert.Contains("apikey=SECRETKEY", Assert.Single(handler.Requests), StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(HttpStatusCode.Unauthorized, "API key")]
        [InlineData(HttpStatusCode.TooManyRequests, "too fast")]
        [InlineData(HttpStatusCode.InternalServerError, "500")]
        public async Task HttpFailuresAreExplainedWithoutTheKey(HttpStatusCode status, string expected) {
            var (client, _) = Make(_ => new HttpResponseMessage(status));
            var ex = await Assert.ThrowsAsync<IndexerException>(() => client.SearchAsync(new SearchQuery("x"), CancellationToken.None));
            Assert.Contains(expected, ex.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("SECRETKEY", ex.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task NetworkFailureMessageNeverContainsTheKey() {
            var (client, _) = Make(_ => throw new HttpRequestException("failed for https://indexer.example/api?apikey=SECRETKEY"));
            var ex = await Assert.ThrowsAsync<IndexerException>(() => client.SearchAsync(new SearchQuery("x"), CancellationToken.None));
            Assert.DoesNotContain("SECRETKEY", ex.ToString(), StringComparison.Ordinal);
        }

        [Fact]
        public async Task HtmlLoginPageIsReportedClearly() {
            var (client, _) = Make(_ => Ok("<html><body>Please log in"));
            var ex = await Assert.ThrowsAsync<IndexerException>(() => client.GetCapabilitiesAsync(CancellationToken.None));
            Assert.Contains("not a Newznab reply", ex.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task DoctypeIsNotProcessed() {
            var (client, _) = Make(_ => Ok("<?xml version=\"1.0\"?><!DOCTYPE x [<!ENTITY e SYSTEM \"file:///etc/passwd\">]><caps>&e;</caps>"));
            await Assert.ThrowsAsync<IndexerException>(() => client.GetCapabilitiesAsync(CancellationToken.None));
        }

        [Fact]
        public async Task NzbIsReturnedAsIs() {
            var (client, handler) = Make(_ => Ok(Fixture.Text("sample.nzb")));
            var nzb = await client.GetNzbAsync("abc123", CancellationToken.None);
            Assert.Contains("<nzb", System.Text.Encoding.UTF8.GetString(nzb), StringComparison.Ordinal);
            Assert.StartsWith("/api?t=get&id=abc123", Assert.Single(handler.Requests), StringComparison.Ordinal);
        }

        [Fact]
        public async Task ErrorInsteadOfNzbBecomesAMessage() {
            var (client, _) = Make(_ => Ok(Fixture.Text("error.xml")));
            var ex = await Assert.ThrowsAsync<IndexerException>(() => client.GetNzbAsync("abc123", CancellationToken.None));
            Assert.Contains("API key", ex.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task OversizedReplyIsRefused() {
            var (client, _) = Make(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(new string('x', 100)) { Headers = { ContentLength = 50L * 1024 * 1024 } } });
            await Assert.ThrowsAsync<IndexerException>(() => client.SearchAsync(new SearchQuery("x"), CancellationToken.None));
        }

        [Fact]
        public async Task SpacerEnforcesTheGap() {
            using var spacer = new RequestSpacer(TimeSpan.FromMilliseconds(150), TimeProvider.System);
            await spacer.WaitAsync(CancellationToken.None);
            var started = DateTimeOffset.UtcNow;
            await spacer.WaitAsync(CancellationToken.None);
            Assert.True(DateTimeOffset.UtcNow - started >= TimeSpan.FromMilliseconds(120));
        }
    }
}
