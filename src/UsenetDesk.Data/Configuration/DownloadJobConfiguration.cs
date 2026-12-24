using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UsenetDesk.Core.Downloads;

namespace UsenetDesk.Data.Configuration {
    public sealed class DownloadJobConfiguration : IEntityTypeConfiguration<DownloadJob> {
        public void Configure(EntityTypeBuilder<DownloadJob> builder) {
            builder.ToTable("DownloadJob");
            builder.HasKey(job => job.Id);
            builder.Property(job => job.Name).IsRequired().HasMaxLength(300);
            builder.Property(job => job.State).HasConversion<string>().HasMaxLength(20);
            builder.Property(job => job.Message).HasMaxLength(1000);
            builder.Property(job => job.ResultPath).HasMaxLength(1000);
            builder.HasIndex(job => new { job.State, job.Position });
        }
    }
}
