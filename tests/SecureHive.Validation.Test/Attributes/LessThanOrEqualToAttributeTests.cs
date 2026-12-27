namespace SecureHive.Validation.Test;

public sealed class LessThanOrEqualToAttributeTests
{
    [Theory]
    [MemberData(nameof(ValidValues))]
    public void Validate_ValueAtOrBelowMaximum_AddsNoError(ValidationAttribute attribute, object? value)
    {
        // Arrange

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Theory]
    [MemberData(nameof(InvalidValues))]
    public void Validate_ValueAboveMaximumOrIncompatible_AddsError(ValidationAttribute attribute, object value)
    {
        // Arrange

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Single(context.Errors);
    }

    public static TheoryData<ValidationAttribute, object?> ValidValues => new()
    {
        { new LessThanOrEqualToAttribute(10), 10 },
        { new LessThanOrEqualToAttribute(2.5d), 1.5d },
        { new LessThanOrEqualToAttribute('b'), 'a' },
        { new LessThanOrEqualToAttribute(10), null }
    };

    public static TheoryData<ValidationAttribute, object> InvalidValues => new()
    {
        { new LessThanOrEqualToAttribute(10), 11 },
        { new LessThanOrEqualToAttribute(10m), 11m },
        { new LessThanOrEqualToAttribute(10), "9" }
    };
}
