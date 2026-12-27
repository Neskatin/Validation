using SecureHive.ErrorOr;

namespace SecureHive.Validation;

/// <summary>
/// Provides asynchronous validation for an object.
/// </summary>
public interface IAsyncValidatableObject
{
    /// <summary>
    /// Validates the current object asynchronously.
    /// </summary>
    /// <param name="serviceProvider">The service provider available to custom validation.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A successful result when the object is valid; otherwise, the validation errors.</returns>
    Task<ErrorOr<Success>> ValidateAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default);
}
