namespace SecureHive.Validation.Test;

public sealed class LessThanAttributeTests
{
    [Theory]
    [MemberData(nameof(ValidValues))]
    public void Validate_ValueBelowMaximum_AddsNoError(ValidationAttribute attribute, object? value)
    {
        // Arrange

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Theory]
    [MemberData(nameof(InvalidValues))]
    public void Validate_ValueAtOrAboveMaximumOrIncompatible_AddsError(ValidationAttribute attribute, object value)
    {
        // Arrange

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Single(context.Errors);
    }

    public static TheoryData<ValidationAttribute, object?> ValidValues => new()
    {
        { new LessThanAttribute(10), 9 },
        { new LessThanAttribute(2.5m), 1.5m },
        { new LessThanAttribute(new DateTime(2026, 1, 1)), new DateTime(2025, 1, 1) },
        { new LessThanAttribute(10), null }
    };

    public static TheoryData<ValidationAttribute, object> InvalidValues => new()
    {
        { new LessThanAttribute(10), 10 },
        { new LessThanAttribute(10L), 11L },
        { new LessThanAttribute(10), "9" }
    };
}
