using UsenetDesk.Client;
using UsenetDesk.Core.Paths;
using UsenetDesk.Core.Theming;
using UsenetDesk.Tui.App;
using UsenetDesk.Tui.Backend;
using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Terminal;
using UsenetDesk.Tui.Views;

var folder = new UserFolder(Environment.GetEnvironmentVariable("USENETDESK_HOME") is { Length: > 0 } home ? home : UserFolder.Default().Root);
folder.EnsureCreated();
using var client = new DaemonClient(folder);
try {
    using var startup = new CancellationTokenSource(TimeSpan.FromSeconds(20));
    await new DaemonLauncher(client).EnsureRunningAsync(TimeSpan.FromSeconds(15), startup.Token);
} catch (Exception ex) when (ex is DaemonUnavailableException or OperationCanceledException) {
    await Console.Error.WriteLineAsync($"The UsenetDesk background service could not be started: {ex.Message}");
    await Console.Error.WriteLineAsync("Run './usenetdesk.sh doctor' to see what is missing.");
    return 1;
}

var mode = ColorModeDetector.Detect(Environment.GetEnvironmentVariable);
var themeResult = ThemeLoader.LoadFile(Path.Combine(folder.ThemesDirectory, "terminal.json"));
using var terminal = new ConsoleTerminal(mode);
if (Console.IsInputRedirected || !terminal.Start()) {
    await Console.Error.WriteLineAsync("usenetdesk-tui needs an interactive terminal.");
    return 1;
}

var app = new TuiApp(terminal, new DaemonBackend(client), new ExternalTools(), new TuiPalette(themeResult.Theme, mode), folder.CacheDirectory);
using var quit = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => {
    e.Cancel = true;
    quit.Cancel();
};
try {
    await app.LoopAsync(new GroupListView(), quit.Token);
} catch (OperationCanceledException) {
    // Ctrl+C: leave quietly.
}

return 0;
