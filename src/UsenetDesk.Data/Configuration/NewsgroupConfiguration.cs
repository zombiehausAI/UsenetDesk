using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UsenetDesk.Core.Groups;

namespace UsenetDesk.Data.Configuration {
    public sealed class NewsgroupConfiguration : IEntityTypeConfiguration<Newsgroup> {
        public void Configure(EntityTypeBuilder<Newsgroup> builder) {
            builder.ToTable("Newsgroup");
            builder.HasKey(group => group.Id);
            builder.Property(group => group.Name).IsRequired().HasMaxLength(255);
            builder.Property(group => group.Description).HasMaxLength(1000);
            builder.Property(group => group.Section).HasConversion<string>().HasMaxLength(20);
            builder.HasIndex(group => group.Name).IsUnique();
            builder.OwnsOne(group => group.Retention, retention => {
                retention.Property(period => period.Amount).HasColumnName("RetentionAmount");
                retention.Property(period => period.Unit).HasColumnName("RetentionUnit").HasConversion<string>().HasMaxLength(20);
            });
        }
    }
}
