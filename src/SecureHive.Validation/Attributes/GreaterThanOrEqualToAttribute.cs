namespace SecureHive.Validation;

/// <summary>
/// Validates that a comparable value is greater than or equal to a configured minimum.
/// </summary>
/// <param name="minimum">The inclusive minimum accepted value.</param>
public sealed class GreaterThanOrEqualToAttribute(object minimum) : ValidationAttribute
{
    /// <summary>
    /// Gets or sets the minimum valid value.
    /// </summary>
    public object Minimum { get; init; } = minimum;

    /// <inheritdoc />
    public override void Validate<TPropertyType>(ValidationContext context, TPropertyType value, string propertyName)
    {
        if (value is null)
            return;

        if (value is IComparable comparable)
        {
            if (value.GetType() == Minimum.GetType())
            {
                if (comparable.CompareTo(Minimum) >= 0)
                    return;
            }
            else
            {
                try
                {
                    if (comparable.CompareTo(Minimum) >= 0)
                        return;
                }
                catch (ArgumentException)
                {
                }
            }
        }

        context.ValidationFailed(
            propertyName,
            Code ?? "Validation.GreaterThanOrEqualTo",
            Description ?? "The {DisplayName} field must be greater than or equal to {Minimum}."
        );
    }

    /// <inheritdoc />
    public override void AddMetaData(Dictionary<string, object?> meta) => meta[ValidationMetadataKeys.Minimum] = Minimum;
}
