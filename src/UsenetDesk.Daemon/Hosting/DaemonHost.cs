using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Config;
using UsenetDesk.Core.Paths;
using UsenetDesk.Core.Settings;
using UsenetDesk.Daemon.Api;
using UsenetDesk.Daemon.Hubs;
using UsenetDesk.Daemon.Secrets;
using UsenetDesk.Data;
using UsenetDesk.Data.Settings;
using UsenetDesk.Data.Sqlite;
using UsenetDesk.Security;

namespace UsenetDesk.Daemon.Hosting {
    /// <summary>Builds the daemon: a Kestrel host on a private Unix socket, never a TCP port.</summary>
    public static class DaemonHost {
        public static WebApplication Build(UserFolder folder, string[] args) {
            var config = new BootstrapConfigStore(folder).Load();
            var databasePath = string.IsNullOrWhiteSpace(config.DatabasePath) ? folder.DatabaseFile : config.DatabasePath;

            var builder = WebApplication.CreateBuilder(args);
            builder.Host.UseSystemd();
            builder.WebHost.ConfigureKestrel(kestrel => kestrel.ListenUnixSocket(folder.SocketFile));

            builder.Services.AddSingleton(folder);
            builder.Services.AddSingleton(config);
            builder.Services.AddSingleton<IDbContextFactory<UsenetDeskDbContext>>(new SqliteContextFactory(databasePath));
            builder.Services.AddSingleton<ISettingsStore, DbSettingsStore>();
            builder.Services.AddSingleton(_ => new SecretVault(new MasterKeyFile(folder.MasterKeyFile)));
            builder.Services.AddSingleton<StatusService>();
            builder.Services.AddHostedService(provider => new SocketPermissionService(folder.SocketFile, provider.GetRequiredService<IHostApplicationLifetime>()));
            builder.Services.AddSignalR();

            var app = builder.Build();
            StatusEndpoints.Map(app);
            app.MapHub<EventsHub>(ApiRoutes.EventsHub);
            return app;
        }

        /// <summary>Applies database migrations, then marks the daemon ready.</summary>
        public static async Task PrepareAsync(WebApplication app, CancellationToken cancellationToken) {
            var factory = app.Services.GetRequiredService<IDbContextFactory<UsenetDeskDbContext>>();
            await new SqliteMigrator(factory).MigrateAsync(cancellationToken);
            app.Services.GetRequiredService<StatusService>().DatabaseReady = true;
        }
    }
}
