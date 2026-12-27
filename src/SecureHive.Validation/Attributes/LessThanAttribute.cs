namespace SecureHive.Validation;

/// <summary>
/// Validates that a comparable value is less than a configured maximum.
/// </summary>
/// <param name="maximum">The exclusive maximum accepted value.</param>
public sealed class LessThanAttribute(object maximum) : ValidationAttribute
{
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
            if (value.GetType() == Maximum.GetType())
            {
                if (comparable.CompareTo(Maximum) < 0)
                    return;
            }
            else
            {
                try
                {
                    if (comparable.CompareTo(Maximum) < 0)
                        return;
                }
                catch (ArgumentException)
                {
                }
            }
        }

        context.ValidationFailed(
            propertyName,
            Code ?? "Validation.LessThan",
            Description ?? "The {DisplayName} field must be less than {Maximum}."
        );
    }

    /// <inheritdoc />
    public override void AddMetaData(Dictionary<string, object?> meta) => meta[ValidationMetadataKeys.Maximum] = Maximum;
}
