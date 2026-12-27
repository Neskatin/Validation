namespace SecureHive.Validation;

/// <summary>
/// Validates that a value with a count or length is within a configured range.
/// </summary>
/// <param name="minimumLength">The minimum accepted number of items.</param>
/// <param name="maximumLength">The maximum accepted number of items.</param>
public sealed class LengthAttribute(int minimumLength, int maximumLength) : ValidationAttribute
{
    /// <summary>
    /// Gets the minimum valid length.
    /// </summary>
    public int MinimumLength { get; } = minimumLength;

    /// <summary>
    /// Gets the maximum valid length.
    /// </summary>
    public int MaximumLength { get; } = maximumLength;

    /// <inheritdoc />
    public override void Validate<TPropertyType>(ValidationContext context, TPropertyType value, string propertyName)
    {
        if (value is null)
            return;

        var length = value switch
        {
            string stringValue => stringValue.Length,
            Array array => array.Length,
            System.Collections.ICollection collection => collection.Count,
            System.Collections.IEnumerable enumerable => CountEnumerable(enumerable),
            _ => -1
        };

        if (length >= MinimumLength && length <= MaximumLength)
            return;

        context.ValidationFailed(
            propertyName,
            Code ?? "Validation.Length",
            Description ?? "The {DisplayName} field must contain between {MinimumLength} and {MaximumLength} items."
        );
    }

    /// <inheritdoc />
    public override void AddMetaData(Dictionary<string, object?> meta)
    {
        meta[ValidationMetadataKeys.MinimumLength] = MinimumLength;
        meta[ValidationMetadataKeys.MaximumLength] = MaximumLength;
    }

    private long CountEnumerable(System.Collections.IEnumerable enumerable)
    {
        var count = 0L;

        foreach (var _ in enumerable)
        {
            count++;

            if (count > MaximumLength)
                return count;
        }

        return count;
    }
}
