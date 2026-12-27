namespace SecureHive.Validation.Test;

public sealed class CompareAttributeTests
{
    [Theory]
    [MemberData(nameof(ValidComparisons))]
    public void Validate_SatisfiedComparison_AddsNoError(CompareType compareType, object? value, object? otherValue)
    {
        // Arrange
        var attribute = new CompareAttribute("Other", compareType);
        var context = CreateContext(otherValue);

        // Act
        attribute.Validate(context, value, AttributeTestHelper.PropertyName);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Theory]
    [MemberData(nameof(InvalidComparisons))]
    public void Validate_UnsatisfiedOrIncompatibleComparison_AddsError(
        CompareType compareType,
        object? value,
        object? otherValue
    )
    {
        // Arrange
        var attribute = new CompareAttribute("Other", compareType);
        var context = CreateContext(otherValue);

        // Act
        attribute.Validate(context, value, AttributeTestHelper.PropertyName);

        // Assert
        Assert.Single(context.Errors);
    }

    [Fact]
    public void AddMetaData_OtherProperty_AddsPropertyName()
    {
        // Arrange
        var attribute = new CompareAttribute("Other");
        var metadata = new Dictionary<string, object?>();

        // Act
        attribute.AddMetaData(metadata);

        // Assert
        Assert.Equal("Other", metadata[ValidationMetadataKeys.OtherProperty]);
    }

    public static TheoryData<CompareType, object?, object?> ValidComparisons => new()
    {
        { CompareType.Equal, "same", "same" },
        { CompareType.NotEqual, 1, 2 },
        { CompareType.Greater, 2.5m, 1.5m },
        { CompareType.GreaterOrEqual, new DateTime(2025, 1, 1), new DateTime(2025, 1, 1) },
        { CompareType.Less, 'a', 'b' },
        { CompareType.LessOrEqual, null, null },
        { CompareType.GreaterOrEqual, 2, 1 },
        { CompareType.LessOrEqual, 1, 2 },
        { CompareType.Less, null, 1 },
        { CompareType.Greater, 1, null },
        { CompareType.Equal, null, null },
        { CompareType.NotEqual, null, 1 }
    };

    public static TheoryData<CompareType, object?, object?> InvalidComparisons => new()
    {
        { CompareType.Equal, "left", "right" },
        { CompareType.NotEqual, true, true },
        { CompareType.Greater, 1, 2 },
        { CompareType.GreaterOrEqual, 1d, 2d },
        { CompareType.Less, 2L, 1L },
        { CompareType.LessOrEqual, "1", 2 },
        { CompareType.Greater, new(), new() },
        { CompareType.Greater, 1, 1 },
        { CompareType.Less, 1, 1 },
        { CompareType.Greater, null, 1 },
        { CompareType.Less, 1, null },
        { CompareType.NotEqual, null, null },
        { CompareType.Equal, null, 1 },
        { (CompareType)99, 1, 1 }
    };

    private static ValidationContext CreateContext(object? otherValue)
    {
        var context = new ValidationContext();
        context.PropertyMetaData["Other"] = new() { [ValidationMetadataKeys.Value] = otherValue };
        return context;
    }
}
