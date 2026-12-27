using System.Text.RegularExpressions;

namespace SecureHive.Validation.Sample;

internal static class SynchronousValidationSample
{
    public static void Run()
    {
        var request = new SynchronousRegistrationRequest
        {
            UserName = "admin",
            Email = "person@example.org",
            Age = 16,
            Roles = ["owner", "billing", "support", "audit"],
            Profile = new()
            {
                DisplayName = null
            }
        };

        SampleOutput.PrintErrors("Synchronous validation with nullable nested profile", request.Validate());
    }
}

[ValidatableObject]
internal sealed partial class SynchronousRegistrationRequest
{
    [System.ComponentModel.DisplayName("User name")]
    [DataClassification("Private")]
    [Required(Description = "{DisplayName} is required.")]
    [Length(3, 20, Description = "{DisplayName} must be between {MinimumLength} and {MaximumLength} characters.")]
    [DisallowedValue("admin", Code = "Registration.UserName.Reserved", Description = "{DisplayName} cannot be '{DisallowedValue}'.")]
    public string? UserName { get; init; }

    [System.ComponentModel.DisplayName("Email address")]
    [DataClassification('*')]
    [Required(Description = "{DisplayName} is required.")]
    [Length(0, 254, Description = "{DisplayName} is too long.")]
    [Regex(typeof(SynchronousRegistrationRequest), nameof(EmailAddressRegex), Description = "{DisplayName} is not in the correct format.")]
    public string? Email { get; init; }

    [System.ComponentModel.DisplayName("Age")]
    [Range(18, 130, Description = "{DisplayName} must be between {Minimum} and {Maximum}.")]
    public int Age { get; init; }

    [System.ComponentModel.DisplayName("Roles")]
    [Length(1, 3, Description = "Choose between {MinimumLength} and {MaximumLength} {PropertyName}.")]
    public string[] Roles { get; init; } = [];

    public NullableRegistrationProfile? Profile { get; init; }

    [ValidationCustomization]
    private void ValidateCustomRules(ValidationContext context)
    {
        if (Email is not null && !Email.EndsWith("@example.com", StringComparison.OrdinalIgnoreCase))
        {
            context.PropertyMetaData[nameof(Email)]["RequiredDomain"] = "example.com";

            context.ValidationFailed(
                nameof(Email),
                "Registration.Email.Domain",
                "{DisplayName} must use the {RequiredDomain} domain."
            );
        }
    }

    [GeneratedRegex("^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailAddressRegex();
}

[ValidatableObject]
internal sealed partial class NullableRegistrationProfile
{
    [System.ComponentModel.DisplayName("Display name")]
    [Required(Description = "{DisplayName} is required.")]
    public string? DisplayName { get; init; }
}
