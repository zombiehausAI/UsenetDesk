using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace UsenetDesk.Daemon.Tests {
    /// <summary>A tiny Newznab server on a loopback port, remembering what it was asked.</summary>
    internal sealed class FakeIndexer : IAsyncDisposable {
        private const string Caps = "<caps><server title=\"Fake Indexer\"/><limits max=\"50\"/><searching><search available=\"yes\"/><tv-search available=\"yes\"/><movie-search available=\"no\"/></searching><categories><category id=\"2000\" name=\"Movies\"/></categories></caps>";
        private const string Rss = "<rss xmlns:newznab=\"http://www.newznab.com/DTD/2010/feeds/attributes/\"><channel><item><title>Release.One</title><guid>abc</guid><newznab:attr name=\"size\" value=\"1000\"/><newznab:attr name=\"poster\" value=\"p\"/></item></channel></rss>";
        private const string Nzb = "<?xml version=\"1.0\"?><nzb xmlns=\"http://www.newzbin.com/DTD/2003/nzb\"/>";
        private readonly WebApplication _app;

        private FakeIndexer(WebApplication app, string address) {
            _app = app;
            Address = address;
        }

        public string Address { get; }

        public string RequiredKey { get; set; } = "goodkey";

        public List<string> Queries { get; } = [];

        public static async Task<FakeIndexer> StartAsync() {
            var builder = WebApplication.CreateSlimBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            var app = builder.Build();
            var holder = new FakeIndexer[1];
            app.MapGet("/api", (HttpContext http) => {
                var self = holder[0];
                self.Queries.Add(http.Request.QueryString.Value ?? string.Empty);
                if (http.Request.Query["apikey"] != self.RequiredKey) {
                    return Results.Content("<error code=\"100\" description=\"Incorrect user credentials\"/>", "application/xml");
                }

                var body = http.Request.Query["t"].ToString() switch {
                    "caps" => Caps,
                    "get" => Nzb,
                    _ => Rss,
                };
                return Results.Content(body, "application/xml");
            });
            await app.StartAsync();
            var address = app.Urls.First();
            holder[0] = new FakeIndexer(app, address);
            return holder[0];
        }

        public async ValueTask DisposeAsync() {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }
}
