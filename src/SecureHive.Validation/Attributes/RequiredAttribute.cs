using System.Collections;

namespace SecureHive.Validation;

/// <summary>
/// Validates that a value is present.
/// </summary>
public sealed class RequiredAttribute : ValidationAttribute
{
    /// <summary>
    /// Gets or sets a value indicating whether empty strings are valid.
    /// </summary>
    public bool AllowEmptyStrings { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the default value is valid.
    /// </summary>
    public bool AllowDefault { get; init; }

    /// <inheritdoc />
    public override void Validate<TPropertyType>(ValidationContext context, TPropertyType value, string propertyName)
    {
        if (IsValid(value))
            return;

        context.ValidationFailed(
            propertyName,
            Code ?? "Validation.Required",
            Description ?? "The {DisplayName} field is required."
        );
    }

    /// <inheritdoc />
    public override void AddMetaData(Dictionary<string, object?> meta)
    {
    }

    private bool IsValid<TPropertyType>(TPropertyType value)
    {
        if (value is null)
            return false;

        if (value is string stringValue)
            return AllowEmptyStrings || !string.IsNullOrWhiteSpace(stringValue);

        if (value is ICollection { Count: 0 })
            return false;

        if (value is IEnumerable enumerable && IsEmpty(enumerable))
            return false;

        return AllowDefault || !EqualityComparer<TPropertyType>.Default.Equals(value, default);
    }

    private static bool IsEmpty(IEnumerable enumerable)
    {
        var enumerator = enumerable.GetEnumerator();

        using (enumerator as IDisposable)
        {
            return !enumerator.MoveNext();
        }
    }
}
