using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UsenetDesk.Core.Settings;

namespace UsenetDesk.Data.Configuration {
    public sealed class SettingConfiguration : IEntityTypeConfiguration<Setting> {
        public void Configure(EntityTypeBuilder<Setting> builder) {
            builder.ToTable("Setting");
            builder.HasKey(setting => setting.Key);
            builder.Property(setting => setting.Key).HasMaxLength(200);
            builder.Property(setting => setting.Value).IsRequired();
        }
    }
}
