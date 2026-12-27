#pragma warning disable ASP0029

using Microsoft.Extensions.Validation;
using SecureHive.ErrorOr;

namespace SecureHive.Validation.AspNetCore.IntegrationTest;

public sealed class SecureHiveValidatableInfoTests
{
    [Fact]
    public void Validate_InvalidSynchronousObject_AddsErrorWithPath()
    {
        // Arrange
        var info = new SecureHiveValidatableInfo(null);
        var context = new ValidateContext { ValidationOptions = new(), CurrentValidationPath = "request" };

        // Act
        info.Validate(new SynchronousObject(), context);

        // Assert
        Assert.NotNull(context.ValidationErrors);
        Assert.Equal("request.Name", Assert.Single(context.ValidationErrors).Key);
    }

    [Fact]
    public void Validate_AsynchronousObject_ThrowsInvalidOperationException()
    {
        // Arrange
        var info = new SecureHiveValidatableInfo(null);
        var context = new ValidateContext { ValidationOptions = new() };

        // Act
        var exception = Record.Exception(() => info.Validate(new AsynchronousObject(), context));

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    private sealed class SynchronousObject : IValidatableObject
    {
        public ErrorOr<Success> Validate()
        {
            var context = new ValidationContext();
            context.ValidationFailed("Name", "Test.Invalid", "Invalid.");
            return context.ToResult();
        }
    }

    private sealed class AsynchronousObject : IAsyncValidatableObject
    {
        public Task<ErrorOr<Success>> ValidateAsync(
            IServiceProvider serviceProvider,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(new ValidationContext().ToResult());
    }
}

#pragma warning restore ASP0029
