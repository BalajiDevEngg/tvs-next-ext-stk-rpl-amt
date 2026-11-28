using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace StockReplenishment.Api.Data;

public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
