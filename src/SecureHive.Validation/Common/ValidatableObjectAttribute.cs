namespace SecureHive.Validation;

/// <summary>
/// Marks a partial type for source-generated validation methods.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
public sealed class ValidatableObjectAttribute : Attribute;
