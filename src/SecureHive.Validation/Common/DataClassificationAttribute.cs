namespace SecureHive.Validation;

/// <summary>
/// Controls how a property's value is represented in validation error descriptions.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class DataClassificationAttribute : Attribute
{
    /// <summary>
    /// Initializes an instance that replaces the property value with a classification label.
    /// </summary>
    /// <param name="classification">The label to use in place of the property value.</param>
    public DataClassificationAttribute(string classification)
    {
        Classification = classification;
    }

    /// <summary>
    /// Initializes an instance that masks every character of the property value.
    /// </summary>
    /// <param name="replacementCharacter">The character used to mask the property value.</param>
    public DataClassificationAttribute(char replacementCharacter)
    {
        ReplacementCharacter = replacementCharacter;
    }

    /// <summary>
    /// Gets the classification label used in error descriptions.
    /// </summary>
    public string? Classification { get; }

    /// <summary>
    /// Gets the character used to mask property values in error descriptions.
    /// </summary>
    public char? ReplacementCharacter { get; }
}
