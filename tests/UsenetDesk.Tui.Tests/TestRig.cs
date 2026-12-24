using UsenetDesk.TestSupport;
using UsenetDesk.Core.Theming;
using UsenetDesk.Tui.App;
using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Views;

namespace UsenetDesk.Tui.Tests {
    /// <summary>Runs the whole application against a scripted keyboard and an in-memory backend.</summary>
    internal sealed class TestRig : IDisposable {
        private readonly string _cache = Path.Combine(Path.GetTempPath(), "usenetdesk-tui-test-" + Guid.NewGuid().ToString("N"));

        public FakeDeskBackend Backend { get; } = new();

        public FakeTools Tools { get; } = new();

        public FakeTerminal? Terminal { get; private set; }

        public string CacheDirectory => _cache;

        public async Task<FakeTerminal> RunAsync(string keys, View? first = null) {
            Terminal = new FakeTerminal(keys);
            var app = new TuiApp(Terminal, Backend, Tools, new TuiPalette(BuiltInThemes.Dark, ColorMode.TrueColor), _cache);
            await app.LoopAsync(first ?? new GroupListView(), CancellationToken.None);
            return Terminal;
        }

        public void Dispose() {
            if (Directory.Exists(_cache)) {
                Directory.Delete(_cache, true);
            }
        }
    }
}
