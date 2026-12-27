using System.Resources;
using SecureHive.Validation.AspNetCore;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for adding SecureHive validation to ASP.NET Core applications.
/// </summary>
public static class SecureHiveValidationServiceCollectionExtensions
{
    /// <summary>
    /// Adds automatic SecureHive validation for Minimal API endpoint parameters.
    /// </summary>
    /// <param name="services">The service collection to add validation to.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSecureHiveValidation(this IServiceCollection services)
        => AddSecureHiveValidationCore(services, null);

    /// <summary>
    /// Adds validation with error codes translated using the resource type and the request's Accept-Language header.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="resourceType">The type identifying the embedded .resx resource.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSecureHiveValidation(this IServiceCollection services, Type resourceType)
    {
        ArgumentNullException.ThrowIfNull(resourceType);

        return services.AddSecureHiveValidation(new ResourceManager(resourceType));
    }

    /// <summary>
    /// Adds validation with error codes translated using the resources and the request's Accept-Language header.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="resourceManager">The manager for the embedded .resx resources.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddSecureHiveValidation(this IServiceCollection services, ResourceManager resourceManager)
    {
        ArgumentNullException.ThrowIfNull(resourceManager);

        return AddSecureHiveValidationCore(services, resourceManager);
    }

    private static IServiceCollection AddSecureHiveValidationCore(IServiceCollection services, ResourceManager? resourceManager)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (resourceManager is not null)
            services.AddHttpContextAccessor();

        services.AddValidation(options =>
        {
#pragma warning disable ASP0029
            for (var index = options.Resolvers.Count - 1; index >= 0; index--)
            {
                if (options.Resolvers[index] is SecureHiveValidatableInfoResolver)
                    options.Resolvers.RemoveAt(index);
            }

            options.Resolvers.Insert(0, new SecureHiveValidatableInfoResolver(resourceManager));
#pragma warning restore ASP0029
        });

        return services;
    }
}
