namespace SecureHive.Validation.Test;

public sealed class GreaterThanAttributeTests
{
    [Theory]
    [MemberData(nameof(ValidValues))]
    public void Validate_ValueAboveMinimum_AddsNoError(ValidationAttribute attribute, object? value)
    {
        // Arrange

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Theory]
    [MemberData(nameof(InvalidValues))]
    public void Validate_ValueAtOrBelowMinimumOrIncompatible_AddsError(ValidationAttribute attribute, object value)
    {
        // Arrange

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Single(context.Errors);
    }

    [Fact]
    public void AddMetaData_Minimum_AddsMinimum()
    {
        // Arrange
        var attribute = new GreaterThanAttribute(10);
        var metadata = new Dictionary<string, object?>();

        // Act
        attribute.AddMetaData(metadata);

        // Assert
        Assert.Equal(10, metadata[ValidationMetadataKeys.Minimum]);
    }

    public static TheoryData<ValidationAttribute, object?> ValidValues => new()
    {
        { new GreaterThanAttribute(10), 11 },
        { new GreaterThanAttribute(1.5m), 2.5m },
        { new GreaterThanAttribute(new DateTime(2025, 1, 1)), new DateTime(2026, 1, 1) },
        { new GreaterThanAttribute(10), null }
    };

    public static TheoryData<ValidationAttribute, object> InvalidValues => new()
    {
        { new GreaterThanAttribute(10), 10 },
        { new GreaterThanAttribute(10L), 9L },
        { new GreaterThanAttribute(10), "11" },
        { new GreaterThanAttribute(10), new() }
    };
}
