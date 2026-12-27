#pragma warning disable ASP0029

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Resources;
using Microsoft.Extensions.Validation;

namespace SecureHive.Validation.AspNetCore;

internal sealed class SecureHiveValidatableInfoResolver(ResourceManager? resourceManager) : IValidatableInfoResolver
{
    private readonly SecureHiveValidatableInfo _validatableInfo = new(resourceManager);

    public bool TryGetValidatableTypeInfo(
        Type type,
        [NotNullWhen(true)] out IValidatableTypeInfo? validatableInfo
    )
    {
        if (typeof(IAsyncValidatableObject).IsAssignableFrom(type) ||
            typeof(IValidatableObject).IsAssignableFrom(type))
        {
            validatableInfo = _validatableInfo;
            return true;
        }

        validatableInfo = null;
        return false;
    }

    public bool TryGetValidatableParameterInfo(
        ParameterInfo parameterInfo,
        [NotNullWhen(true)] out IValidatableParameterInfo? validatableInfo
    )
    {
        validatableInfo = null;
        return false;
    }
}

#pragma warning restore ASP0029
