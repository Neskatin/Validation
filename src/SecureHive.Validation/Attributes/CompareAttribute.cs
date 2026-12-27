namespace SecureHive.Validation;

/// <summary>
/// Specifies the comparison performed by <see cref="CompareAttribute"/>.
/// </summary>
public enum CompareType
{
    /// <summary>Requires both values to be equal.</summary>
    Equal,
    /// <summary>Requires both values to be different.</summary>
    NotEqual,
    /// <summary>Requires the validated value to be greater than the comparison value.</summary>
    Greater,
    /// <summary>Requires the validated value to be greater than or equal to the comparison value.</summary>
    GreaterOrEqual,
    /// <summary>Requires the validated value to be less than the comparison value.</summary>
    Less,
    /// <summary>Requires the validated value to be less than or equal to the comparison value.</summary>
    LessOrEqual,
}

/// <summary>
/// Validates a value by comparing it with another property on the containing object.
/// </summary>
/// <param name="otherProperty">The name of the property to compare with.</param>
/// <param name="compare">The comparison to perform.</param>
public sealed class CompareAttribute(string otherProperty, CompareType compare = CompareType.Equal) : ValidationAttribute
{
    /// <summary>
    /// Gets the property to compare with.
    /// </summary>
    public string OtherProperty { get; } = otherProperty;

    /// <summary>
    /// Gets the comparison performed by this attribute.
    /// </summary>
    public CompareType CompareType { get; } = compare;

    /// <inheritdoc />
    public override void Validate<TPropertyType>(ValidationContext context, TPropertyType value, string propertyName)
    {
        var comparisonValue = context.PropertyMetaData[OtherProperty].GetValueOrDefault(ValidationMetadataKeys.Value);
        var isValid = CompareType switch
        {
            CompareType.Equal => Equals(value, comparisonValue),
            CompareType.NotEqual => !Equals(value, comparisonValue),
            CompareType.Greater => TryCompare(value, comparisonValue, out var result) && result > 0,
            CompareType.GreaterOrEqual => TryCompare(value, comparisonValue, out var result) && result >= 0,
            CompareType.Less => TryCompare(value, comparisonValue, out var result) && result < 0,
            CompareType.LessOrEqual => TryCompare(value, comparisonValue, out var result) && result <= 0,
            _ => false
        };

        if (isValid)
            return;

        context.ValidationFailed(
            propertyName,
            Code ?? "Validation.Compare",
            Description ?? "The {DisplayName} field does not match {OtherProperty}."
        );
    }

    private static bool TryCompare(object? left, object? right, out int result)
    {
        if (left is null || right is null)
        {
            result = left is null && right is null ? 0 : left is null ? -1 : 1;
            return true;
        }

        if (left is not IComparable comparable)
        {
            result = 0;
            return false;
        }

        try
        {
            result = comparable.CompareTo(right);
            return true;
        }
        catch (ArgumentException)
        {
            result = 0;
            return false;
        }
    }

    /// <inheritdoc />
    public override void AddMetaData(Dictionary<string, object?> meta) => meta[ValidationMetadataKeys.OtherProperty] = OtherProperty;
}
