using System.Text.RegularExpressions;

namespace SecureHive.Validation.Sample;

internal static class AsynchronousValidationSample
{
    public static async Task RunAsync()
    {
        var request = new AsynchronousRegistrationRequest
        {
            UserName = "admin",
            Email = "person@example.com",
            Age = 16,
            Roles = ["owner", "billing", "support", "audit"],
            IsUserNameAlreadyTaken = true
        };

        var result = await request.ValidateAsync(
            EmptyServiceProvider.Instance,
            CancellationToken.None
        );

        SampleOutput.PrintErrors("Asynchronous validation with custom rules", result);
    }
}

[ValidatableObject]
internal sealed partial class AsynchronousRegistrationRequest
{
    [Validation.DisplayName("User name")]
    [Required(Description = "{DisplayName} is required.")]
    [Length(3, 20, Description = "{DisplayName} must be between {MinimumLength} and {MaximumLength} characters.")]
    [DisallowedValue("admin", Code = "Registration.UserName.Reserved", Description = "{DisplayName} cannot be '{DisallowedValue}'.")]
    public string? UserName { get; init; }

    [System.ComponentModel.DisplayName("Email address")]
    [Required(Description = "{DisplayName} is required.")]
    [Length(0, 254, Description = "{DisplayName} is too long.")]
    [Regex(typeof(RegistrationRegexes), nameof(RegistrationRegexes.EmailAddress), Description = "{DisplayName} is not in the correct format.")]
    public string? Email { get; init; }

    [System.ComponentModel.DisplayName("Age")]
    [Range(18, 130, Description = "{DisplayName} must be between {Minimum} and {Maximum}.")]
    public int Age { get; init; }

    [System.ComponentModel.DisplayName("Roles")]
    [Length(1, 3, Description = "Choose between {MinimumLength} and {MaximumLength} {PropertyName}.")]
    public string[] Roles { get; init; } = [];

    public bool IsUserNameAlreadyTaken { get; init; }

    [ValidationCustomization]
    private async ValueTask ValidateCustomRulesAsync(
        ValidationContext context,
        CancellationToken cancellationToken
    )
    {
        await Task.Delay(TimeSpan.FromMilliseconds(10), cancellationToken);

        if (IsUserNameAlreadyTaken)
        {
            context.ValidationFailed(
                nameof(UserName),
                "Registration.UserName.Taken",
                "{DisplayName} is already taken."
            );
        }
    }
}

internal static partial class RegistrationRegexes
{
    [GeneratedRegex("^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$", RegexOptions.CultureInvariant)]
    internal static partial Regex EmailAddress();
}
