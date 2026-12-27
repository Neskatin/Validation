namespace SecureHive.Validation.Sample;

internal sealed class DisallowedValueAttribute(string disallowedValue) : ValidationAttribute
{
    public string DisallowedValue { get; } = disallowedValue;

    public override void Validate<TPropertyType>(ValidationContext context, TPropertyType value, string propertyName)
    {
        if (value is not string stringValue ||
            !string.Equals(stringValue, DisallowedValue, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        context.ValidationFailed(
            propertyName,
            Code ?? "Validation.Invalid",
            Description ?? "The {DisplayName} field is invalid."
        );
    }

    public override void AddMetaData(Dictionary<string, object?> meta) => meta["DisallowedValue"] = DisallowedValue;
}
