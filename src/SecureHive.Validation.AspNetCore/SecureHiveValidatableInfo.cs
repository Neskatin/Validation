#pragma warning disable ASP0029

using System.Diagnostics.CodeAnalysis;
using System.Resources;
using Microsoft.Extensions.Validation;
using SecureHive.ErrorOr;

namespace SecureHive.Validation.AspNetCore;

internal sealed class SecureHiveValidatableInfo(ResourceManager? resourceManager) : IValidatableTypeInfo
{
    private readonly ValidationErrorLocalizer? _localizer = resourceManager is null ? null : new(resourceManager);

    public async Task ValidateAsync(
        object? value,
        ValidateContext context,
        CancellationToken cancellationToken
    )
    {
        if (value is IAsyncValidatableObject asyncValidatableObject)
        {
            var result = await asyncValidatableObject.ValidateAsync(
                context.ServiceProvider ?? EmptyServiceProvider.Instance,
                cancellationToken
            ).ConfigureAwait(false);

            if (result.IsError)
                AddErrors(value, context, result.Errors);

            return;
        }

        ValidateSynchronously(value, context);
    }

    public void Validate(object? value, ValidateContext context)
    {
        if (value is IAsyncValidatableObject)
            throw new InvalidOperationException($"The type '{value.GetType()}' requires asynchronous validation.");

        ValidateSynchronously(value, context);
    }

    public bool TryFindProperty(
        string propertyName,
        ValidationOptions validationOptions,
        [NotNullWhen(true)] out IValidatablePropertyInfo? validatablePropertyInfo
    )
    {
        validatablePropertyInfo = null;
        return false;
    }

    private void ValidateSynchronously(object? value, ValidateContext context)
    {
        if (value is not IValidatableObject validatableObject)
            return;

        var result = validatableObject.Validate();

        if (result.IsError)
            AddErrors(value, context, result.Errors);
    }

    private void AddErrors(object value, ValidateContext context, IReadOnlyList<Error> errors)
    {
        if (errors.Count == 0)
            return;

        var culture = ValidationErrorLocalizer.GetRequestCulture(context.ServiceProvider);

        foreach (var error in errors)
        {
            var propertyName = GetPropertyName(error);

            context.AddValidationError(new ValidationError
            {
                Name = propertyName ?? context.CurrentValidationPath,
                Path = GetValidationPath(propertyName, context.CurrentValidationPath),
                ErrorMessage = _localizer?.GetDescription(error, culture) ?? error.Description,
                Container = value
            });
        }
    }

    private static string? GetPropertyName(Error error)
    {
        return error.Metadata is not null &&
               error.Metadata.TryGetValue(ValidationMetadataKeys.PropertyName, out var value) &&
               value is string propertyName &&
               !string.IsNullOrEmpty(propertyName)
            ? propertyName
            : null;
    }

    private static string GetValidationPath(string? propertyName, string validationPath)
    {
        if (propertyName is null)
            return validationPath;

        return string.IsNullOrEmpty(validationPath)
            ? propertyName
            : $"{validationPath}.{propertyName}";
    }

    private sealed class EmptyServiceProvider : IServiceProvider
    {
        public static readonly EmptyServiceProvider Instance = new();

        public object? GetService(Type serviceType) => null;
    }
}

#pragma warning restore ASP0029
