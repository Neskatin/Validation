namespace SecureHive.Validation.Test;

internal static class AttributeTestHelper
{
    internal const string PropertyName = "Value";

    internal static ValidationContext Validate<T>(ValidationAttribute attribute, T value)
    {
        var context = new ValidationContext();

        attribute.Validate(context, value, PropertyName);

        return context;
    }
}
