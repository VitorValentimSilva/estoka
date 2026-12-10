namespace Estoka.Infrastructure.Persistence;

/// <summary>Internal system key/value (e.g. the date of the last demo reset).</summary>
public sealed class SystemSetting
{
    public const string LastDemoResetKey = "demo.last_reset_utc";

    public required string Key { get; set; }
    public required string Value { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
