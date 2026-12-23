using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace UsenetDesk.Data.Configuration {
    /// <summary>Stores times as UTC milliseconds since 1970, so they sort and compare correctly in any database.</summary>
    public sealed class UnixTimeConverter : ValueConverter<DateTimeOffset, long> {
        public UnixTimeConverter()
            : base(value => value.ToUnixTimeMilliseconds(), value => DateTimeOffset.FromUnixTimeMilliseconds(value)) {
        }
    }
}
