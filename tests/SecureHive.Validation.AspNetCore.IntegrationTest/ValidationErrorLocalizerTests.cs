using System.Globalization;
using System.Resources;
using SecureHive.ErrorOr;

namespace SecureHive.Validation.AspNetCore.IntegrationTest;

public sealed class ValidationErrorLocalizerTests
{
    [Theory]
    [InlineData("Registration.Name.Required", "Benutzername ist erforderlich.")]
    [InlineData("Missing.Message", "Benutzername is required.")]
    public void GetDescription_ErrorCodeResourceKey_PreservesEnglishError(string code, string expected)
    {
        // Arrange
        var localizer = new ValidationErrorLocalizer(new ResourceManager(typeof(ValidationMessages)));
        var context = new ValidationContext();
        context.PropertyMetaData["Name"] = new()
        {
            [ValidationMetadataKeys.DisplayName] = "User name",
            [ValidationMetadataKeys.DisplayNameResourceKey] = "Registration.UserName"
        };
        context.ValidationFailed("Name", code, "{DisplayName} is required.");
        var error = Assert.Single(context.Errors);

        // Act
        var description = localizer.GetDescription(error, CultureInfo.GetCultureInfo("de"));

        // Assert
        Assert.Equal(expected, description);
        Assert.Equal("User name is required.", error.Description);
        Assert.Equal(code, error.Code);
        Assert.Equal("User name", error.Metadata![ValidationMetadataKeys.DisplayName]);
        Assert.Equal("User name", context.PropertyMetaData["Name"][ValidationMetadataKeys.DisplayName]);
    }

    [Theory]
    [InlineData("Registration.UserName", "Registration.UserName ist erforderlich.")]
    [InlineData("Literal name", "Literal name ist erforderlich.")]
    public void GetDescription_StandardDisplayNameMetadata_RetainsLiteral(string displayName, string expected)
    {
        // Arrange
        var localizer = new ValidationErrorLocalizer(new ResourceManager(typeof(ValidationMessages)));
        var metadata = new Dictionary<string, object> { [ValidationMetadataKeys.DisplayName] = displayName };
        var error = Error.Validation("Registration.Name.Required", "Original description", metadata);

        // Act
        var description = localizer.GetDescription(error, CultureInfo.GetCultureInfo("de-CH"));

        // Assert
        Assert.Equal(expected, description);
        Assert.Equal(displayName, metadata[ValidationMetadataKeys.DisplayName]);
    }

    [Theory]
    [InlineData("[redacted]", "[redacted]")]
    [InlineData('*', "******")]
    public void GetDescription_MissingErrorResource_FormatsTemplateWithMaskedValue(object classification, string expected)
    {
        // Arrange
        var localizer = new ValidationErrorLocalizer(new ResourceManager(typeof(ValidationMessages)));
        var context = new ValidationContext();
        context.PropertyMetaData["Name"] = new()
        {
            [ValidationMetadataKeys.DisplayName] = "User name",
            [ValidationMetadataKeys.DisplayNameResourceKey] = "Registration.UserName",
            [ValidationMetadataKeys.Value] = "secret",
            [ValidationMetadataKeys.DataClassification] = classification
        };
        context.ValidationFailed("Name", "Missing.Code", "{DisplayName}: {Value} is invalid.");

        // Act
        var description = localizer.GetDescription(Assert.Single(context.Errors), CultureInfo.GetCultureInfo("de"));

        // Assert
        Assert.Equal($"Benutzername: {expected} is invalid.", description);
        Assert.DoesNotContain("secret", description);
    }

    [Theory]
    [InlineData("[redacted]", "[redacted]")]
    [InlineData('*', "******")]
    public void GetDescription_ClassifiedValue_FormatsTranslationWithMaskedValue(object classification, string expected)
    {
        // Arrange
        var localizer = new ValidationErrorLocalizer(new ResourceManager(typeof(ValidationMessages)));
        var error = Error.Validation("Validation.Classified", "Original description", new Dictionary<string, object>
        {
            [ValidationMetadataKeys.Value] = "secret",
            [ValidationMetadataKeys.DataClassification] = classification
        });

        // Act
        var description = localizer.GetDescription(error, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal($"Value {expected} is invalid.", description);
        Assert.DoesNotContain("secret", description);
    }
}
