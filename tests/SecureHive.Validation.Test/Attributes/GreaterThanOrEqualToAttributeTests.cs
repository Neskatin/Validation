namespace SecureHive.Validation.Test;

public sealed class GreaterThanOrEqualToAttributeTests
{
    [Theory]
    [MemberData(nameof(ValidValues))]
    public void Validate_ValueAtOrAboveMinimum_AddsNoError(ValidationAttribute attribute, object? value)
    {
        // Arrange

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Theory]
    [MemberData(nameof(InvalidValues))]
    public void Validate_ValueBelowMinimumOrIncompatible_AddsError(ValidationAttribute attribute, object value)
    {
        // Arrange

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Single(context.Errors);
    }

    public static TheoryData<ValidationAttribute, object?> ValidValues => new()
    {
        { new GreaterThanOrEqualToAttribute(10), 10 },
        { new GreaterThanOrEqualToAttribute(1.5d), 2.5d },
        { new GreaterThanOrEqualToAttribute('b'), 'b' },
        { new GreaterThanOrEqualToAttribute(10), null }
    };

    public static TheoryData<ValidationAttribute, object> InvalidValues => new()
    {
        { new GreaterThanOrEqualToAttribute(10), 9 },
        { new GreaterThanOrEqualToAttribute(10m), 9m },
        { new GreaterThanOrEqualToAttribute(10), "10" }
    };
}
