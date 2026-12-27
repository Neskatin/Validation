namespace SecureHive.Validation;

/// <summary>
/// Marks a method as the custom validation hook for source-generated validation.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ValidationCustomizationAttribute : Attribute;
