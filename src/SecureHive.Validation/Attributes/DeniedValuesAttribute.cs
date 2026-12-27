namespace SecureHive.Validation;

/// <summary>
/// Validates that a value is not one of a configured set of values.
/// </summary>
/// <param name="values">The values rejected by the validator.</param>
public sealed class DeniedValuesAttribute(params object?[] values) : ValidationAttribute
{
    /// <summary>
    /// Gets the denied values.
    /// </summary>
    public object?[] Values { get; } = values;

    /// <inheritdoc />
    public override void Validate<TPropertyType>(ValidationContext context, TPropertyType value, string propertyName)
    {
        if (!Values.Contains(value))
            return;

        context.ValidationFailed(
            propertyName,
            Code ?? "Validation.DeniedValues",
            Description ?? "The {DisplayName} field is invalid."
        );
    }

    /// <inheritdoc />
    public override void AddMetaData(Dictionary<string, object?> meta)
    {
        meta[ValidationMetadataKeys.Values] = string.Join(", ", Values.Select(value =>
            Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)
        ));
    }
}
