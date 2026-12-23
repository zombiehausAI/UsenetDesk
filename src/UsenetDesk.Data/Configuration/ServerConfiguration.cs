using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UsenetDesk.Core.Servers;

namespace UsenetDesk.Data.Configuration {
    public sealed class ServerConfiguration : IEntityTypeConfiguration<Server> {
        public void Configure(EntityTypeBuilder<Server> builder) {
            builder.ToTable("Server");
            builder.HasKey(server => server.Id);
            builder.Property(server => server.Name).IsRequired().HasMaxLength(200);
            builder.Property(server => server.Host).IsRequired().HasMaxLength(255);
            builder.Property(server => server.Username).HasMaxLength(255);
            builder.Property(server => server.PostingReport).HasMaxLength(500);
            builder.Property(server => server.PostingMode).HasConversion<string>().HasMaxLength(20);
            builder.Property(server => server.PostingCapability).HasConversion<string>().HasMaxLength(20);
            builder.Ignore(server => server.CanPost);
            builder.HasIndex(server => server.Priority);
        }
    }
}
