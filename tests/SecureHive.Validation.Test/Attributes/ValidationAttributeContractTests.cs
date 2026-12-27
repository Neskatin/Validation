namespace SecureHive.Validation.Test;

public sealed class ValidationAttributeContractTests
{
    [Theory]
    [MemberData(nameof(InvalidValues))]
    public void Validate_InvalidValue_ReturnsDefaultCodeAndFormattedDescription(
        ValidationAttribute attribute,
        object value,
        string expectedCode,
        string expectedDescription
    )
    {
        // Arrange
        var context = new ValidationContext();
        context.PropertyMetaData["Value"] = new()
        {
            [ValidationMetadataKeys.PropertyName] = "Value",
            [ValidationMetadataKeys.DisplayName] = "Test value",
            [ValidationMetadataKeys.Value] = value
        };
        context.PropertyMetaData["Other"] = new() { [ValidationMetadataKeys.Value] = "other" };
        attribute.AddMetaData(context.PropertyMetaData["Value"]);

        // Act
        attribute.Validate(context, value, "Value");

        // Assert
        var error = Assert.Single(context.Errors);
        Assert.Equal(ErrorOr.ErrorType.Validation, error.Type);
        Assert.Equal(expectedCode, error.Code);
        Assert.Equal(expectedDescription, error.Description);
        Assert.Equal("Value", error.Metadata![ValidationMetadataKeys.PropertyName]);
    }

    public static TheoryData<ValidationAttribute, object, string, string> InvalidValues => new()
    {
        { new RequiredAttribute(), "", "Validation.Required", "The Test value field is required." },
        { new AllowedValuesAttribute("allowed"), "invalid", "Validation.AllowedValues", "The Test value field is invalid." },
        { new DeniedValuesAttribute("invalid"), "invalid", "Validation.DeniedValues", "The Test value field is invalid." },
        { new Base64StringAttribute(), "invalid", "Validation.Base64String", "The Test value field is not a valid Base64 string." },
        { new CompareAttribute("Other"), "invalid", "Validation.Compare", "The Test value field does not match Other." },
        { new GreaterThanAttribute(5), 5, "Validation.GreaterThan", "The Test value field must be greater than 5." },
        { new GreaterThanOrEqualToAttribute(5), 4, "Validation.GreaterThanOrEqualTo", "The Test value field must be greater than or equal to 5." },
        { new LessThanAttribute(5), 5, "Validation.LessThan", "The Test value field must be less than 5." },
        { new LessThanOrEqualToAttribute(5), 6, "Validation.LessThanOrEqualTo", "The Test value field must be less than or equal to 5." },
        { new IsInEnumAttribute(), 99, "Validation.IsInEnum", "The Test value field has a range of values which does not include '99'." },
        { new LengthAttribute(2, 3), "a", "Validation.Length", "The Test value field must contain between 2 and 3 items." },
        { new RangeAttribute(1, 5), 6, "Validation.Range", "The Test value field must be between 1 and 5." },
        { new RegexAttribute("^[0-9]+$"), "invalid", "Validation.Regex", "The Test value field is not in the correct format." }
    };
}
