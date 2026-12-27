using System.Text.RegularExpressions;

namespace SecureHive.Validation.Sample.AotApp;

[Flags]
internal enum Permissions
{
    None = 0,
    Read = 1,
    Write = 2
}

[ValidatableObject]
internal sealed partial class RegistrationRequest
{
    [DisplayName("User name", ResourceKey = "Registration.UserName")]
    [Required]
    [Length(3, 20)]
    public string? UserName { get; init; }

    [Regex(typeof(RegistrationRequest), nameof(EmailRegex))]
    public string? Email { get; init; }

    [DisplayName("Age", ResourceKey = "Registration.Age")]
    [Range(18, 130)]
    public int Age { get; init; }

    [IsInEnum]
    public Permissions Permissions { get; init; }

    [GeneratedRegex("^[^@\\s]+@[^@\\s]+$")]
    private static partial Regex EmailRegex();
}
