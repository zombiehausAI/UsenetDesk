using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UsenetDesk.Core.Posting;

namespace UsenetDesk.Data.Configuration {
    public sealed class IdentityConfiguration : IEntityTypeConfiguration<Identity> {
        public void Configure(EntityTypeBuilder<Identity> builder) {
            builder.ToTable("Identity");
            builder.HasKey(identity => identity.Id);
            builder.Property(identity => identity.Label).IsRequired().HasMaxLength(100);
            builder.Property(identity => identity.DisplayName).HasMaxLength(200);
            builder.Property(identity => identity.Email).IsRequired().HasMaxLength(320);
        }
    }
}
