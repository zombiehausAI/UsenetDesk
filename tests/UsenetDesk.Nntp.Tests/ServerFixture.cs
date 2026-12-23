using UsenetDesk.Nntp.Connections;
using UsenetDesk.TestSupport;

namespace UsenetDesk.Nntp.Tests {
    internal static class ServerFixture {
        public static FakeNntpServer WithArticles(Action<FakeServerOptions>? configure = null) {
            var options = new FakeServerOptions();
            options.Articles.Add(new FakeArticle(1, "<one@example.com>", "Hello world", "alice@example.com", "Tue, 22 Dec 2026 10:00:00 +0000", string.Empty, "First body\r\n.dotted line\r\nlast"));
            options.Articles.Add(new FakeArticle(2, "<two@example.com>", "Re: Hello world", "bob@example.com", "Tue, 22 Dec 2026 11:00:00 +0000", "<one@example.com>", "Second body"));
            options.Articles.Add(new FakeArticle(3, "<three@example.com>", "Another", "carol@example.com", "Wed, 23 Dec 2026 09:00:00 +0000", string.Empty, "Third body"));
            configure?.Invoke(options);
            return new FakeNntpServer(options);
        }

        public static NntpEndpoint EndpointFor(FakeNntpServer server, string user = "", string password = "") {
            return new NntpEndpoint("127.0.0.1", server.Port, UseTls: false, user, password);
        }

        public static async Task<NntpConnection> ConnectAsync(FakeNntpServer server, string user = "", string password = "") {
            var endpoint = EndpointFor(server, user, password);
            var connection = await NntpConnection.ConnectAsync(endpoint, CancellationToken.None);
            await connection.SignInAsync(endpoint, CancellationToken.None);
            return connection;
        }
    }
}
