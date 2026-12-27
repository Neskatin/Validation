namespace SecureHive.Validation.Sample.Cases.AspNetCore.ValidationDisabled;

internal static class ValidationDisabledCase
{
    public static IEndpointRouteBuilder MapValidationDisabledCase(
        this IEndpointRouteBuilder endpoints
    )
    {
        endpoints.MapPost(
            "/validation-disabled/registrations",
            (UnvalidatedRegistrationRequest request) => TypedResults.Ok(request)
        ).DisableValidation();

        return endpoints;
    }
}

[ValidatableObject]
internal sealed partial class UnvalidatedRegistrationRequest
{
    [Required(Description = "Name is required.")]
    public string? Name { get; init; }
}
