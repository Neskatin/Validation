namespace SecureHive.Validation.Sample;

internal static class NonNullableNestedObjectSample
{
    public static void Run()
    {
        var request = new NonNullableNestedRegistrationRequest
        {
            Profile = new()
            {
                DisplayName = null
            }
        };

        SampleOutput.PrintErrors("Synchronous validation with non-nullable nested profile", request.Validate());
    }
}

[ValidatableObject]
internal sealed partial class NonNullableNestedRegistrationRequest
{
    public required NonNullableRegistrationProfile Profile { get; init; }
}

[ValidatableObject]
internal sealed partial class NonNullableRegistrationProfile
{
    [System.ComponentModel.DisplayName("Display name")]
    [Required(Description = "{DisplayName} is required.")]
    public string? DisplayName { get; init; }
}
