using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Config;
using UsenetDesk.Core.Paths;
using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Search;
using UsenetDesk.Core.Settings;
using UsenetDesk.Daemon.Api;
using UsenetDesk.Daemon.Groups;
using UsenetDesk.Daemon.Posting;
using UsenetDesk.Daemon.Reading;
using UsenetDesk.Daemon.Downloads;
using UsenetDesk.Daemon.Indexers;
using UsenetDesk.Daemon.Servers;
using UsenetDesk.Daemon.Hubs;
using UsenetDesk.Daemon.Secrets;
using UsenetDesk.Data;
using UsenetDesk.Data.Queries;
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
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddSingleton<IHeaderIngest, SqliteHeaderIngest>();
            builder.Services.AddSingleton<IArticleSearch, SqliteArticleSearch>();
            builder.Services.AddSingleton<ArticleQueries>();
            builder.Services.AddSingleton<ServerPoolRegistry>();
            builder.Services.AddSingleton<ServerService>();
            builder.Services.AddSingleton<GroupService>();
            builder.Services.AddSingleton<SyncService>();
            builder.Services.AddSingleton<ThreadService>();
            builder.Services.AddSingleton<ArticleContentService>();
            builder.Services.AddSingleton<IdentityService>();
            builder.Services.AddSingleton<DraftService>();
            builder.Services.AddSingleton<ComposeService>();
            builder.Services.AddSingleton<PostingServerChooser>();
            builder.Services.AddSingleton<PostingService>();
            builder.Services.AddSingleton<IndexerClientFactory>();
            builder.Services.AddSingleton<IndexerService>();
            builder.Services.AddSingleton<ReleaseSearchService>();
            builder.Services.AddSingleton<DownloadFolders>();
            builder.Services.AddSingleton<DownloadWorker>();
            builder.Services.AddHostedService(provider => provider.GetRequiredService<DownloadWorker>());
            builder.Services.AddSingleton<DownloadQueueService>();
            builder.Services.AddHostedService(provider => new SocketPermissionService(folder.SocketFile, provider.GetRequiredService<IHostApplicationLifetime>()));
            builder.Services.AddSignalR();

            var app = builder.Build();
            app.UseMiddleware<ApiErrorMiddleware>();
            StatusEndpoints.Map(app);
            ServerEndpoints.Map(app);
            GroupEndpoints.Map(app);
            ReaderEndpoints.Map(app);
            PostingEndpoints.Map(app);
            IndexerEndpoints.Map(app);
            DownloadEndpoints.Map(app);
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
