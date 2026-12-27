namespace SecureHive.Validation.Sample.Cases.AspNetCore.Synchronous;

internal static class SynchronousValidationCase
{
    public static IEndpointRouteBuilder MapSynchronousValidationCase(
        this IEndpointRouteBuilder endpoints
    )
    {
        endpoints.MapPost(
            "/synchronous/registrations",
            (SynchronousRegistrationRequest request) => TypedResults.Ok(request)
        );

        return endpoints;
    }
}

[ValidatableObject]
internal sealed partial class SynchronousRegistrationRequest
{
    [DisplayName("User name", ResourceKey = "Registration.UserName")]
    [Required(Code = "Validation.Required", Description = "{DisplayName} is required.")]
    [Length(3, 20, Description = "{DisplayName} must be between {MinimumLength} and {MaximumLength} characters.")]
    public string? UserName { get; init; }

    [DisplayName("Age", ResourceKey = "Registration.Age")]
    [Range(18, 130, Description = "{DisplayName} must be between {Minimum} and {Maximum}.")]
    public int Age { get; init; }
}
