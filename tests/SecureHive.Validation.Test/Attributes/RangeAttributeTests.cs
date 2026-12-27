namespace SecureHive.Validation.Test;

public sealed class RangeAttributeTests
{
    [Theory]
    [MemberData(nameof(ValidValues))]
    public void Validate_ValueInsideInclusiveRange_AddsNoError(ValidationAttribute attribute, object? value)
    {
        // Arrange

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Theory]
    [MemberData(nameof(InvalidValues))]
    public void Validate_ValueOutsideRangeOrIncompatible_AddsError(ValidationAttribute attribute, object value)
    {
        // Arrange

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Single(context.Errors);
    }

    [Fact]
    public void AddMetaData_Range_AddsBounds()
    {
        // Arrange
        var attribute = new RangeAttribute(1, 10);
        var metadata = new Dictionary<string, object?>();

        // Act
        attribute.AddMetaData(metadata);

        // Assert
        Assert.Equal(1, metadata[ValidationMetadataKeys.Minimum]);
        Assert.Equal(10, metadata[ValidationMetadataKeys.Maximum]);
    }

    public static TheoryData<ValidationAttribute, object?> ValidValues => new()
    {
        { new RangeAttribute(1, 10), 1 },
        { new RangeAttribute(1m, 10m), 10m },
        { new RangeAttribute(new DateTime(2025, 1, 1), new DateTime(2025, 12, 31)), new DateTime(2025, 6, 1) },
        { new RangeAttribute(1, 10), null }
    };

    public static TheoryData<ValidationAttribute, object> InvalidValues => new()
    {
        { new RangeAttribute(1, 10), 11 },
        { new RangeAttribute(1d, 10d), 0d },
        { new RangeAttribute(1, 10), "5" },
        { new RangeAttribute(1, 10), new() }
    };
}
