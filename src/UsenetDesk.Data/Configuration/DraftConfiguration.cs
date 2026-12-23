using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UsenetDesk.Core.Posting;

namespace UsenetDesk.Data.Configuration {
    public sealed class DraftConfiguration : IEntityTypeConfiguration<Draft> {
        public void Configure(EntityTypeBuilder<Draft> builder) {
            builder.ToTable("Draft");
            builder.HasKey(draft => draft.Id);
            builder.Property(draft => draft.Kind).HasConversion<string>().HasMaxLength(20);
            builder.Property(draft => draft.MessageId).IsRequired().HasMaxLength(250);
            builder.HasIndex(draft => draft.UpdatedAt);
        }
    }
}
