namespace SecureHive.Validation;

/// <summary>
/// Validates that a comparable value is within a configured range.
/// </summary>
/// <param name="minimum">The inclusive minimum accepted value.</param>
/// <param name="maximum">The inclusive maximum accepted value.</param>
public class RangeAttribute(object minimum, object maximum) : ValidationAttribute
{
    /// <summary>
    /// Gets or sets the minimum valid value.
    /// </summary>
    public object Minimum { get; init; } = minimum;

    /// <summary>
    /// Gets or sets the maximum valid value.
    /// </summary>
    public object Maximum { get; init; } = maximum;

    /// <inheritdoc />
    public override void Validate<TPropertyType>(ValidationContext context, TPropertyType value, string propertyName)
    {
        if (value is null)
            return;

        if (value is IComparable comparable)
        {
            if (value.GetType() == Minimum.GetType() && value.GetType() == Maximum.GetType())
            {
                if (comparable.CompareTo(Minimum) >= 0 && comparable.CompareTo(Maximum) <= 0)
                    return;
            }
            else
            {
                try
                {
                    if (comparable.CompareTo(Minimum) >= 0 && comparable.CompareTo(Maximum) <= 0)
                        return;
                }
                catch (ArgumentException)
                {
                }
            }
        }

        context.ValidationFailed(
            propertyName,
            Code ?? "Validation.Range",
            Description ?? "The {DisplayName} field must be between {Minimum} and {Maximum}."
        );
    }

    /// <inheritdoc />
    public override void AddMetaData(Dictionary<string, object?> meta)
    {
        meta[ValidationMetadataKeys.Minimum] = Minimum;
        meta[ValidationMetadataKeys.Maximum] = Maximum;
    }
}
