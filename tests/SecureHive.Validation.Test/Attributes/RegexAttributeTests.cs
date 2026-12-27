using System.Text.RegularExpressions;

namespace SecureHive.Validation.Test;

public sealed class RegexAttributeTests
{
    [Theory]
    [InlineData("ABC-123")]
    [InlineData(null)]
    public void Validate_MatchingOrNullString_AddsNoError(string? value)
    {
        // Arrange
        var attribute = new RegexAttribute("^[A-Z]{3}-[0-9]{3}$");

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Theory]
    [InlineData("abc-123")]
    [InlineData(123)]
    [InlineData(true)]
    public void Validate_NonMatchingStringOrOtherType_AddsError(object value)
    {
        // Arrange
        var attribute = new RegexAttribute("^[A-Z]{3}-[0-9]{3}$");

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Single(context.Errors);
    }

    [Fact]
    public void Validate_RegexInstance_PreservesPatternAndOptions()
    {
        // Arrange
        var regex = new Regex("^[a-z]+$", RegexOptions.IgnoreCase);
        var attribute = new RegexAttribute(regex);

        // Act
        var context = AttributeTestHelper.Validate(attribute, "ABC");

        // Assert
        Assert.Equal("^[a-z]+$", attribute.Pattern);
        Assert.Empty(context.Errors);
    }

    [Fact]
    public void Constructor_FactoryArguments_ThrowsNotSupportedException()
    {
        // Arrange

        // Act
        var exception = Record.Exception(() => new RegexAttribute(typeof(RegexAttributeTests), "CreateRegex"));

        // Assert
        Assert.IsType<NotSupportedException>(exception);
    }
}
