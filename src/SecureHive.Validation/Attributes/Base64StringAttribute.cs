namespace SecureHive.Validation;

/// <summary>
/// Validates that a string is a valid Base64 encoded string.
/// </summary>
public sealed class Base64StringAttribute : ValidationAttribute
{
    /// <inheritdoc />
    public override void Validate<TPropertyType>(ValidationContext context, TPropertyType value, string propertyName)
    {
        if (value is null)
            return;

        if (value is string stringValue)
        {
            try
            {
                _ = Convert.FromBase64String(stringValue);
                return;
            }
            catch (FormatException)
            {
            }
        }

        context.ValidationFailed(
            propertyName,
            Code ?? "Validation.Base64String",
            Description ?? "The {DisplayName} field is not a valid Base64 string."
        );
    }

    /// <inheritdoc />
    public override void AddMetaData(Dictionary<string, object?> meta)
    {
    }
}
