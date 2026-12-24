using Microsoft.Extensions.DependencyInjection;
using Photino.Blazor;
using UsenetDesk.Client;
using UsenetDesk.Core.Paths;
using UsenetDesk.UI;
using UsenetDesk.UI.Hosting;
using UsenetDesk.UI.State;
using UsenetDesk.UI.Theming;

var folder = UserFolder.Default();
folder.EnsureCreated();
var images = new ImageCache();
var picker = new NzbPicker();
var schemeHandler = new ImageSchemeHandler(images);

var builder = PhotinoBlazorApp.CreateBuilder(args);
builder.Services.AddSingleton(folder);
builder.Services.AddSingleton(images);
builder.Services.AddSingleton<DaemonSession>();
builder.Services.AddSingleton<IDeskBackend>(provider => provider.GetRequiredService<DaemonSession>().Backend);
builder.Services.AddSingleton<ThemeProvider>();
builder.Services.AddSingleton<DiscussionsViewModel>();
builder.Services.AddSingleton<ServerSetupViewModel>();
builder.Services.AddSingleton<ComposeViewModel>();
builder.Services.AddSingleton(picker);
builder.Services.AddSingleton<NavigationViewModel>();
builder.Services.AddSingleton<SearchViewModel>();
builder.Services.AddSingleton<IndexerSetupViewModel>();
builder.Services.AddSingleton<QueueViewModel>();
builder.Services.AddSingleton(provider => new ImageViewerViewModel(images, provider.GetRequiredService<IDeskBackend>(), Path.Combine(folder.DownloadsDirectory, "pictures")));
builder.RootComponents.Add<App>("#app");
builder.ConfigureMainWindow(window => {
    window.SetTitle("UsenetDesk").SetSize(1400, 880).SetMinSize(900, 600);
    window.RegisterCustomSchemeHandler("usenetdesk", (Photino.NET.PhotinoWindow sender, string scheme, string url, out string? contentType) => schemeHandler.Handle(url, out contentType));
    // Developer tools are for debug builds only.
#if DEBUG
    window.SetDevToolsEnabled(true);
#else
    window.SetDevToolsEnabled(false);
#endif
});

await using var app = builder.Build();
picker.Attach(app.MainWindow);
return app.Run();
