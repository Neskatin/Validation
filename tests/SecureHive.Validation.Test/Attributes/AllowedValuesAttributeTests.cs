using System.Globalization;

namespace SecureHive.Validation.Test;

public sealed class AllowedValuesAttributeTests
{
    [Theory]
    [InlineData("active")]
    [InlineData(42)]
    [InlineData(null)]
    public void Validate_AllowedValue_AddsNoError(object? value)
    {
        // Arrange
        var attribute = new AllowedValuesAttribute("active", 42, null);

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Theory]
    [InlineData("inactive")]
    [InlineData(43)]
    [InlineData(true)]
    public void Validate_DisallowedValue_AddsError(object value)
    {
        // Arrange
        var attribute = new AllowedValuesAttribute("active", 42);

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Single(context.Errors);
    }

    [Fact]
    public void AddMetaData_MixedValues_UsesInvariantText()
    {
        // Arrange
        var attribute = new AllowedValuesAttribute("active", 4.2m, null);
        var metadata = new Dictionary<string, object?>();
        var originalCulture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            // Act
            attribute.AddMetaData(metadata);

            // Assert
            Assert.Equal("active, 4.2, ", metadata[ValidationMetadataKeys.Values]);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }
}
