using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Downloads;
using UsenetDesk.Core.Groups;
using UsenetDesk.Core.Indexers;
using UsenetDesk.Core.Posting;
using UsenetDesk.Core.Servers;
using UsenetDesk.Core.Settings;
using UsenetDesk.Data.Configuration;

namespace UsenetDesk.Data {
    /// <summary>The database model. Provider-specific setup and migrations live in the provider projects.</summary>
    public sealed class UsenetDeskDbContext : DbContext {
        public UsenetDeskDbContext(DbContextOptions<UsenetDeskDbContext> options)
            : base(options) {
        }

        public DbSet<Server> Servers => Set<Server>();

        public DbSet<Newsgroup> Newsgroups => Set<Newsgroup>();

        public DbSet<ServerGroup> ServerGroups => Set<ServerGroup>();

        public DbSet<Article> Articles => Set<Article>();

        public DbSet<ArticleLocation> ArticleLocations => Set<ArticleLocation>();

        public DbSet<Setting> Settings => Set<Setting>();

        public DbSet<Identity> Identities => Set<Identity>();

        public DbSet<Draft> Drafts => Set<Draft>();

        public DbSet<Indexer> Indexers => Set<Indexer>();

        public DbSet<DownloadJob> DownloadJobs => Set<DownloadJob>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) {
            configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UnixTimeConverter>();
            configurationBuilder.Properties<DateTimeOffset?>().HaveConversion<NullableUnixTimeConverter>();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder) {
            modelBuilder.ApplyConfiguration(new ServerConfiguration());
            modelBuilder.ApplyConfiguration(new NewsgroupConfiguration());
            modelBuilder.ApplyConfiguration(new ServerGroupConfiguration());
            modelBuilder.ApplyConfiguration(new ArticleConfiguration());
            modelBuilder.ApplyConfiguration(new ArticleLocationConfiguration());
            modelBuilder.ApplyConfiguration(new SettingConfiguration());
            modelBuilder.ApplyConfiguration(new IdentityConfiguration());
            modelBuilder.ApplyConfiguration(new DraftConfiguration());
            modelBuilder.ApplyConfiguration(new IndexerConfiguration());
            modelBuilder.ApplyConfiguration(new DownloadJobConfiguration());
        }
    }
}
