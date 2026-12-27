namespace SecureHive.Validation;

/// <summary>
/// Base class for source-generated property validation attributes.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = true)]
public abstract class ValidationAttribute : Attribute
{
    /// <summary>
    /// Gets the validation error code.
    /// </summary>
    public string? Code { get; init; }

    /// <summary>
    /// Gets the validation error description.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Validates the property value.
    /// </summary>
    /// <typeparam name="TPropertyType">The type of the property value.</typeparam>
    /// <param name="context">The context used to record validation failures.</param>
    /// <param name="value">The property value to validate.</param>
    /// <param name="propertyName">The name of the property being validated.</param>
    public abstract void Validate<TPropertyType>(ValidationContext context, TPropertyType value, string propertyName);

    /// <summary>
    /// Adds attribute-specific values to a property's validation metadata.
    /// </summary>
    /// <param name="meta">The property metadata to populate.</param>
    public abstract void AddMetaData(Dictionary<string, object?> meta);
}
