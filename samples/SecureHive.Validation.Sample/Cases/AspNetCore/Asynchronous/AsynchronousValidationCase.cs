namespace SecureHive.Validation.Sample.Cases.AspNetCore.Asynchronous;

internal static class AsynchronousValidationCase
{
    public static IServiceCollection AddAsynchronousValidationCase(
        this IServiceCollection services
    )
    {
        services.AddSingleton<IUserNameAvailability, UserNameAvailability>();
        return services;
    }

    public static IEndpointRouteBuilder MapAsynchronousValidationCase(
        this IEndpointRouteBuilder endpoints
    )
    {
        endpoints.MapPost(
            "/asynchronous/registrations",
            (AsynchronousRegistrationRequest request) => TypedResults.Ok(request)
        );

        return endpoints;
    }
}

[ValidatableObject]
internal sealed partial class AsynchronousRegistrationRequest
{
    [System.ComponentModel.DisplayName("User name")]
    [Required(Description = "{DisplayName} is required.")]
    public string? UserName { get; init; }

    [ValidationCustomization]
    private async ValueTask ValidateUserNameAsync(
        ValidationContext context,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(UserName))
            return;

        var availability = context.ServiceProvider!
            .GetRequiredService<IUserNameAvailability>();

        if (!await availability.IsAvailableAsync(UserName, cancellationToken))
        {
            context.ValidationFailed(
                nameof(UserName),
                "Registration.UserName.Taken",
                "{DisplayName} is already taken."
            );
        }
    }
}

internal interface IUserNameAvailability
{
    ValueTask<bool> IsAvailableAsync(
        string userName,
        CancellationToken cancellationToken
    );
}

internal sealed class UserNameAvailability : IUserNameAvailability
{
    private static readonly HashSet<string> UnavailableUserNames =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "admin",
            "root"
        };

    public ValueTask<bool> IsAvailableAsync(
        string userName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(!UnavailableUserNames.Contains(userName));
    }
}
