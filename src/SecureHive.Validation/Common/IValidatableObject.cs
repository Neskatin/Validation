using SecureHive.ErrorOr;

namespace SecureHive.Validation;

/// <summary>
/// Provides synchronous validation for an object.
/// </summary>
public interface IValidatableObject
{
    /// <summary>
    /// Validates the current object.
    /// </summary>
    /// <returns>A successful result when the object is valid; otherwise, the validation errors.</returns>
    ErrorOr<Success> Validate();
}
