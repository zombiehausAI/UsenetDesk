using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UsenetDesk.Core.Articles;

namespace UsenetDesk.Data.Configuration {
    public sealed class ArticleLocationConfiguration : IEntityTypeConfiguration<ArticleLocation> {
        public void Configure(EntityTypeBuilder<ArticleLocation> builder) {
            builder.ToTable("ArticleLocation");
            builder.HasKey(location => location.Id);
            builder.HasOne(location => location.Article).WithMany(article => article.Locations).HasForeignKey(location => location.ArticleId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(location => location.ServerGroup).WithMany().HasForeignKey(location => location.ServerGroupId).OnDelete(DeleteBehavior.Cascade);
            builder.HasIndex(location => new { location.ArticleId, location.ServerGroupId }).IsUnique();
            builder.HasIndex(location => new { location.ServerGroupId, location.ArticleNumber });
        }
    }
}
