using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AetherView.App.Data.Configurations;

internal static class SqliteConversions
{
    public static readonly ValueConverter<DateTimeOffset, long> DateTimeOffsetToUtcTicks = new(
        value => value.UtcTicks,
        value => new DateTimeOffset(value, TimeSpan.Zero));

    public static readonly ValueConverter<DateTimeOffset?, long?> NullableDateTimeOffsetToUtcTicks = new(
        value => value.HasValue ? value.Value.UtcTicks : null,
        value => value.HasValue ? new DateTimeOffset(value.Value, TimeSpan.Zero) : null);
}
