namespace SecureHive.Validation.Test;

public sealed class RequiredAttributeTests
{
    [Fact]
    public void Validate_Null_AddsError()
    {
        // Arrange
        var attribute = new RequiredAttribute();

        // Act
        var context = AttributeTestHelper.Validate<string?>(attribute, null);

        // Assert
        Assert.Single(context.Errors);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_EmptyString_AddsError(string value)
    {
        // Arrange
        var attribute = new RequiredAttribute();

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Single(context.Errors);
    }

    [Fact]
    public void Validate_EmptyCollection_AddsError()
    {
        // Arrange
        var attribute = new RequiredAttribute();

        // Act
        var context = AttributeTestHelper.Validate(attribute, Array.Empty<int>());

        // Assert
        Assert.Single(context.Errors);
    }

    [Fact]
    public void Validate_DefaultValues_AddErrors()
    {
        // Arrange
        var attribute = new RequiredAttribute();

        // Act
        var numberContext = AttributeTestHelper.Validate(attribute, 0);
        var booleanContext = AttributeTestHelper.Validate(attribute, false);

        // Assert
        Assert.Single(numberContext.Errors);
        Assert.Single(booleanContext.Errors);
    }

    [Fact]
    public void Validate_AllowedDefaults_AddsNoError()
    {
        // Arrange
        var attribute = new RequiredAttribute { AllowDefault = true, AllowEmptyStrings = true };

        // Act
        var numberContext = AttributeTestHelper.Validate(attribute, 0);
        var stringContext = AttributeTestHelper.Validate(attribute, string.Empty);

        // Assert
        Assert.Empty(numberContext.Errors);
        Assert.Empty(stringContext.Errors);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Validate_AllowDefault_NullRemainsInvalid(bool allowDefault)
    {
        // Arrange
        var attribute = new RequiredAttribute { AllowDefault = allowDefault, AllowEmptyStrings = true };

        // Act
        var context = AttributeTestHelper.Validate<string?>(attribute, null);

        // Assert
        Assert.Single(context.Errors);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Validate_Whitespace_RespectsAllowEmptyStrings(bool allowEmptyStrings, bool expectedError)
    {
        // Arrange
        var attribute = new RequiredAttribute { AllowEmptyStrings = allowEmptyStrings };

        // Act
        var context = AttributeTestHelper.Validate(attribute, " \t\r\n");

        // Assert
        Assert.Equal(expectedError, context.Errors.Count > 0);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void Validate_NullableNumber_RejectsOnlyNull(int? value, bool expectedError)
    {
        // Arrange
        var attribute = new RequiredAttribute();

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Equal(expectedError, context.Errors.Count > 0);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Validate_Iterator_ChecksPresenceAndDisposesEnumerator(bool hasItem)
    {
        // Arrange
        var disposed = false;
        var attribute = new RequiredAttribute();
        var values = Enumerate();

        // Act
        var context = AttributeTestHelper.Validate(attribute, values);

        // Assert
        Assert.Equal(!hasItem, context.Errors.Count > 0);
        Assert.True(disposed);

        IEnumerable<int> Enumerate()
        {
            try
            {
                if (hasItem)
                    yield return 1;

                if (hasItem)
                    throw new InvalidOperationException("Presence validation must stop after the first item.");
            }
            finally
            {
                disposed = true;
            }
        }
    }
}
