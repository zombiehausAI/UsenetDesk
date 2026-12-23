using System.Globalization;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Servers;
using UsenetDesk.TestSupport;

namespace UsenetDesk.Daemon.Tests {
    internal static class NewsFixtures {
        public static string Date(int daysAgo) {
            return DateTimeOffset.UtcNow.AddDays(-daysAgo).ToString("ddd, dd MMM yyyy HH:mm:ss +0000", CultureInfo.InvariantCulture);
        }

        public static FakeNntpServer Server(Action<FakeServerOptions>? configure = null) {
            var options = new FakeServerOptions();
            options.Articles.Add(new FakeArticle(1, "<root@example.com>", "Linux question", "Alice <alice@example.com>", Date(2), string.Empty, "How do I mount a disk?\r\nThanks."));
            options.Articles.Add(new FakeArticle(2, "<reply@example.com>", "Re: Linux question", "Bob <bob@example.com>", Date(1), "<root@example.com>", "Use mount.\r\n\r\n.dotted\r\nbye"));
            options.Articles.Add(new FakeArticle(3, "<other@example.com>", "Other topic \u001b[31mred\u001b[0m", "Carol <carol@example.com>", Date(1), string.Empty, "Hello"));
            configure?.Invoke(options);
            return new FakeNntpServer(options);
        }

        public static ServerInput Input(FakeNntpServer server, string name = "Test server", int priority = 1, string? password = null, string username = "") {
            return new ServerInput(name, "127.0.0.1", server.Port, UseTls: false, username, password, priority, 4, 1, FillOnly: false, Enabled: true, PostingMode.Auto);
        }
    }
}
