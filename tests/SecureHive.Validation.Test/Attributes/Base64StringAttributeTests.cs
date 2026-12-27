namespace SecureHive.Validation.Test;

public sealed class Base64StringAttributeTests
{
    [Theory]
    [InlineData("SGVsbG8=")]
    [InlineData(" SGVs\r\nbG8=\t")]
    [InlineData("")]
    [InlineData(null)]
    public void Validate_ValidString_AddsNoError(string? value)
    {
        // Arrange
        var attribute = new Base64StringAttribute();

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Theory]
    [InlineData("not base64")]
    [InlineData("SGVsbG8")]
    [InlineData("SGVsbG8===")]
    [InlineData("SGVsbG8_")]
    [InlineData(123)]
    [InlineData(true)]
    public void Validate_InvalidTypeOrString_AddsError(object value)
    {
        // Arrange
        var attribute = new Base64StringAttribute();

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Single(context.Errors);
    }
}
