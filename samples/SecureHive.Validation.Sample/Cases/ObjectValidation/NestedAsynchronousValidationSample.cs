namespace SecureHive.Validation.Sample;

internal static class NestedAsynchronousValidationSample
{
    public static async Task RunAsync()
    {
        var request = new NestedAsynchronousRegistrationRequest
        {
            SecurityCheck = new()
            {
                IsEmailCompromised = true
            }
        };

        var result = await request.ValidateAsync(
            EmptyServiceProvider.Instance,
            CancellationToken.None
        );

        SampleOutput.PrintErrors("Asynchronous validation promoted by nested object", result);
    }
}

[ValidatableObject]
internal sealed partial class NestedAsynchronousRegistrationRequest
{
    public RegistrationSecurityCheck? SecurityCheck { get; init; }
}

[ValidatableObject]
internal sealed partial class RegistrationSecurityCheck
{
    public bool IsEmailCompromised { get; init; }

    [ValidationCustomization]
    private async ValueTask ValidateCustomRulesAsync(
        ValidationContext context,
        CancellationToken cancellationToken
    )
    {
        await Task.Delay(TimeSpan.FromMilliseconds(10), cancellationToken);

        if (IsEmailCompromised)
        {
            context.ValidationFailed(
                nameof(IsEmailCompromised),
                "Registration.Email.Compromised",
                "The email address failed the security check."
            );
        }
    }
}
