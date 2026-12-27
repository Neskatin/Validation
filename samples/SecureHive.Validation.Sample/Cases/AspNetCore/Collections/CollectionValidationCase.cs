namespace SecureHive.Validation.Sample.Cases.AspNetCore.Collections;

internal static class CollectionValidationCase
{
    public static IEndpointRouteBuilder MapCollectionValidationCase(
        this IEndpointRouteBuilder endpoints
    )
    {
        endpoints.MapPost(
            "/collections/registrations",
            (List<CollectionRegistrationRequest> requests) =>
                TypedResults.Ok(new { Count = requests.Count })
        );

        return endpoints;
    }
}

[ValidatableObject]
internal sealed partial class CollectionRegistrationRequest
{
    [Required(Description = "Name is required.")]
    public string? Name { get; init; }
}
