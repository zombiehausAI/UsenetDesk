using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UsenetDesk.Core.Groups;

namespace UsenetDesk.Data.Configuration {
    public sealed class ServerGroupConfiguration : IEntityTypeConfiguration<ServerGroup> {
        public void Configure(EntityTypeBuilder<ServerGroup> builder) {
            builder.ToTable("ServerGroup");
            builder.HasKey(serverGroup => serverGroup.Id);
            builder.Property(serverGroup => serverGroup.PostingStatus).HasConversion<string>().HasMaxLength(20);
            builder.HasOne(serverGroup => serverGroup.Server).WithMany().HasForeignKey(serverGroup => serverGroup.ServerId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(serverGroup => serverGroup.Newsgroup).WithMany().HasForeignKey(serverGroup => serverGroup.NewsgroupId).OnDelete(DeleteBehavior.Cascade);
            builder.HasIndex(serverGroup => new { serverGroup.ServerId, serverGroup.NewsgroupId }).IsUnique();
        }
    }
}
