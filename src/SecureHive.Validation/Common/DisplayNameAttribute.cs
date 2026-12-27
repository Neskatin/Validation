namespace SecureHive.Validation;

/// <summary>
/// Specifies a display name and an optional resource key for response translation.
/// </summary>
/// <param name="displayName">The English display name used in validation errors.</param>
[AttributeUsage(AttributeTargets.Property)]
public sealed class DisplayNameAttribute(string displayName)
    : System.ComponentModel.DisplayNameAttribute(displayName)
{
    /// <summary>
    /// Gets the resource key used to translate the display name in HTTP responses.
    /// </summary>
    public string? ResourceKey { get; init; }
}
