using System.Globalization;

namespace SecureHive.Validation.Test;

public sealed class DeniedValuesAttributeTests
{
    [Theory]
    [InlineData("blocked")]
    [InlineData(13)]
    [InlineData(null)]
    public void Validate_DeniedValue_AddsError(object? value)
    {
        // Arrange
        var attribute = new DeniedValuesAttribute("blocked", 13, null);

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Single(context.Errors);
    }

    [Theory]
    [InlineData("allowed")]
    [InlineData(14)]
    [InlineData(false)]
    public void Validate_OtherValue_AddsNoError(object value)
    {
        // Arrange
        var attribute = new DeniedValuesAttribute("blocked", 13);

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Fact]
    public void AddMetaData_MixedValues_UsesInvariantText()
    {
        // Arrange
        var attribute = new DeniedValuesAttribute("blocked", 1.3m, null);
        var metadata = new Dictionary<string, object?>();
        var originalCulture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            // Act
            attribute.AddMetaData(metadata);

            // Assert
            Assert.Equal("blocked, 1.3, ", metadata[ValidationMetadataKeys.Values]);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }
}
