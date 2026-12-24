using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UsenetDesk.Core.Indexers;

namespace UsenetDesk.Data.Configuration {
    public sealed class IndexerConfiguration : IEntityTypeConfiguration<Indexer> {
        public void Configure(EntityTypeBuilder<Indexer> builder) {
            builder.ToTable("Indexer");
            builder.HasKey(indexer => indexer.Id);
            builder.Property(indexer => indexer.Name).IsRequired().HasMaxLength(200);
            builder.Property(indexer => indexer.BaseUrl).IsRequired().HasMaxLength(500);
            builder.HasIndex(indexer => indexer.Priority);
        }
    }
}
