using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace UsenetDesk.Data.Configuration {
    public sealed class NullableUnixTimeConverter : ValueConverter<DateTimeOffset?, long?> {
        public NullableUnixTimeConverter()
            : base(
                value => value.HasValue ? value.Value.ToUnixTimeMilliseconds() : null,
                value => value.HasValue ? DateTimeOffset.FromUnixTimeMilliseconds(value.Value) : null) {
        }
    }
}
