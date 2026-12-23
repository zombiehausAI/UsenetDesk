using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UsenetDesk.Core.Articles;

namespace UsenetDesk.Data.Configuration {
    public sealed class ArticleConfiguration : IEntityTypeConfiguration<Article> {
        public void Configure(EntityTypeBuilder<Article> builder) {
            builder.ToTable("Article");
            builder.HasKey(article => article.Id);
            builder.Property(article => article.MessageId).IsRequired().HasMaxLength(998);
            builder.Property(article => article.Subject).IsRequired();
            builder.Property(article => article.From).IsRequired();
            builder.HasIndex(article => article.MessageId).IsUnique();
            builder.HasIndex(article => article.Date);
        }
    }
}
