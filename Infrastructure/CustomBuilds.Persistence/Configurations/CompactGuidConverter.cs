using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CustomBuilds.Persistence.Configurations;

internal sealed class CompactGuidConverter() : ValueConverter<Guid, string>(
    value => value.ToString("N"),
    value => Guid.Parse(value));
