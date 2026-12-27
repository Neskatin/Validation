using System.Collections;

namespace SecureHive.Validation.Test;

public sealed class LengthAttributeTests
{
    [Fact]
    public void Validate_Null_AddsNoError()
    {
        // Arrange
        var attribute = new LengthAttribute(2, 3);

        // Act
        var context = AttributeTestHelper.Validate<string?>(attribute, null);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Theory]
    [MemberData(nameof(ValidValues))]
    public void Validate_SupportedValueInRange_AddsNoError(object value)
    {
        // Arrange
        var attribute = new LengthAttribute(2, 3);

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Theory]
    [MemberData(nameof(InvalidValues))]
    public void Validate_ValueOutsideRangeOrUnsupported_AddsError(object value)
    {
        // Arrange
        var attribute = new LengthAttribute(2, 3);

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Single(context.Errors);
    }

    [Fact]
    public void AddMetaData_Range_AddsBounds()
    {
        // Arrange
        var attribute = new LengthAttribute(2, 3);
        var metadata = new Dictionary<string, object?>();

        // Act
        attribute.AddMetaData(metadata);

        // Assert
        Assert.Equal(2, metadata[ValidationMetadataKeys.MinimumLength]);
        Assert.Equal(3, metadata[ValidationMetadataKeys.MaximumLength]);
    }

    [Fact]
    public void Validate_IteratorAboveMaximum_StopsEarlyAndDisposesEnumerator()
    {
        // Arrange
        var disposed = false;
        var attribute = new LengthAttribute(2, 3);
        var values = Enumerate();

        // Act
        var context = AttributeTestHelper.Validate(attribute, values);

        // Assert
        Assert.Single(context.Errors);
        Assert.True(disposed);

        IEnumerable<int> Enumerate()
        {
            try
            {
                for (var index = 0; index < 4; index++)
                    yield return index;

                throw new InvalidOperationException("Length validation must stop once the maximum is exceeded.");
            }
            finally
            {
                disposed = true;
            }
        }
    }

    public static TheoryData<object> ValidValues => new()
    {
        "ab",
        new[] { 1, 2, 3 },
        new List<string> { "a", "b" },
        "abc",
        new ArrayList { 1, 2 },
        Yield(2),
        Yield(3)
    };

    public static TheoryData<object> InvalidValues => new()
    {
        "a",
        new[] { 1, 2, 3, 4 },
        new ArrayList(),
        Yield(1),
        Yield(4),
        123
    };

    private static IEnumerable<int> Yield(int count)
    {
        for (var index = 0; index < count; index++)
            yield return index;
    }
}
