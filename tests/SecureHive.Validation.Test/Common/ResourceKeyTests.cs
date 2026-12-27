using System.Text.RegularExpressions;

namespace SecureHive.Validation.Test;

public sealed class ResourceKeyTests
{
    [Fact]
    public void Validate_MultipleRules_PreservesErrorCodesAndEnglishNames()
    {
        // Arrange
        var request = new ResourceKeyRequest();

        // Act
        var errors = request.Validate().Errors;

        // Assert
        Assert.Equal(13, errors.Count);
        Assert.Equal(13, errors.Select(static error => error.Code).Distinct().Count());
        Assert.All(errors, static error =>
        {
            Assert.Equal("User name", error.Metadata![ValidationMetadataKeys.DisplayName]);
            Assert.Contains("User name", error.Description);
            Assert.DoesNotContain("Registration.UserName", error.Description);
            Assert.False(error.Metadata.ContainsKey("ResourceKey"));
        });
        var regexError = Assert.Single(errors, static error => error.Code == "Messages.Regex");
        Assert.Equal("User name is invalid.", regexError.Description);
        Assert.Equal("Registration.UserName", regexError.Metadata![ValidationMetadataKeys.DisplayNameResourceKey]);
    }

    [Fact]
    public void ValidationFailed_ErrorCode_PreservesCodeAndEnglishDescription()
    {
        // Arrange
        var context = new ValidationContext();
        context.PropertyMetaData["Name"] = new() { [ValidationMetadataKeys.DisplayName] = "User name" };

        // Act
        context.ValidationFailed("Name", "Messages.Required", "{DisplayName} is required.");
        context.ValidationFailed("Name", "Messages.Other", "{DisplayName} is invalid.");

        // Assert
        Assert.Equal("User name is required.", context.Errors[0].Description);
        Assert.Equal("Messages.Required", context.Errors[0].Code);
        Assert.False(context.Errors[0].Metadata!.ContainsKey("ResourceKey"));
        Assert.False(context.Errors[1].Metadata!.ContainsKey("ResourceKey"));
        Assert.False(context.PropertyMetaData["Name"].ContainsKey("ResourceKey"));
    }
}

[ValidatableObject]
internal sealed partial class ResourceKeyRequest
{
    [DisplayName("User name", ResourceKey = "Registration.UserName")]
    [Required(Code = "Messages.Required")]
    [AllowedValues(1, Code = "Messages.AllowedValues")]
    [DeniedValues(0, Code = "Messages.DeniedValues")]
    [Base64String(Code = "Messages.Base64String")]
    [Compare(nameof(Other), Code = "Messages.Compare")]
    [GreaterThan(1, Code = "Messages.GreaterThan")]
    [GreaterThanOrEqualTo(1, Code = "Messages.GreaterThanOrEqualTo")]
    [LessThan(-1, Code = "Messages.LessThan")]
    [LessThanOrEqualTo(-1, Code = "Messages.LessThanOrEqualTo")]
    [IsInEnum(Code = "Messages.IsInEnum")]
    [Length(1, 2, Code = "Messages.Length")]
    [Range(1, 2, Code = "Messages.Range")]
    [Regex(typeof(ResourceKeyRequest), nameof(CreateRegex), Code = "Messages.Regex", Description = "{DisplayName} is invalid.")]
    public int Name { get; init; }

    [System.ComponentModel.DisplayName("Other value")]
    public int Other { get; init; } = 1;

    private static Regex CreateRegex() => new("^[a-z]+$");
}
