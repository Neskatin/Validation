using System.Globalization;

namespace SecureHive.Validation.Test;

public sealed class ValidationContextTests
{
    [Fact]
    public void Constructor_NoArguments_InitializesEmptyCollections()
    {
        // Arrange

        // Act
        var context = new ValidationContext();

        // Assert
        Assert.Empty(context.Errors);
        Assert.Empty(context.PropertyMetaData);
        Assert.Null(context.ServiceProvider);
    }

    [Fact]
    public void Constructor_ErrorsAndServiceProvider_UsesProvidedInstances()
    {
        // Arrange
        var errors = new List<ErrorOr.Error>();
        var serviceProvider = new TestServiceProvider();

        // Act
        var context = new ValidationContext(errors, serviceProvider);

        // Assert
        Assert.Same(errors, context.Errors);
        Assert.Same(serviceProvider, context.ServiceProvider);
    }

    [Fact]
    public void ValidationFailed_PropertyMetadata_FormatsDescriptionAndCopiesNonNullMetadata()
    {
        // Arrange
        var context = new ValidationContext();
        context.PropertyMetaData["Age"] = new()
        {
            [ValidationMetadataKeys.Value] = 17,
            [ValidationMetadataKeys.Minimum] = 18,
            ["Optional"] = null
        };

        // Act
        context.ValidationFailed("Age", "Age.Minimum", "{Value} must be at least {Minimum}.");

        // Assert
        var error = Assert.Single(context.Errors);
        Assert.Equal("Age.Minimum", error.Code);
        Assert.Equal("17 must be at least 18.", error.Description);
        Assert.NotNull(error.Metadata);
        Assert.Equal("{Value} must be at least {Minimum}.", error.Metadata![ValidationMetadataKeys.DescriptionTemplate]);
        Assert.Equal(17, error.Metadata![ValidationMetadataKeys.Value]);
        Assert.Equal(18, error.Metadata[ValidationMetadataKeys.Minimum]);
        Assert.False(error.Metadata.ContainsKey("Optional"));
    }

    [Fact]
    public void ValidationFailed_ClassificationLabel_ReplacesValueInDescription()
    {
        // Arrange
        var context = CreateClassifiedContext("Secret");

        // Act
        context.ValidationFailed("Password", "Password.Invalid", "Value '{Value}' is invalid.");

        // Assert
        var error = Assert.Single(context.Errors);
        Assert.Equal("Value 'Secret' is invalid.", error.Description);
        Assert.NotNull(error.Metadata);
        Assert.Equal("original", error.Metadata![ValidationMetadataKeys.Value]);
    }

    [Fact]
    public void ValidationFailed_ReplacementCharacter_MasksEveryValueCharacter()
    {
        // Arrange
        var context = CreateClassifiedContext('#');

        // Act
        context.ValidationFailed("Password", "Password.Invalid", "Value '{Value}' is invalid.");

        // Assert
        var error = Assert.Single(context.Errors);
        Assert.Equal("Value '########' is invalid.", error.Description);
    }

    [Fact]
    public void ValidationFailed_UnknownProperty_AddsPropertyNameMetadata()
    {
        // Arrange
        var context = new ValidationContext();

        // Act
        context.ValidationFailed("Unknown", "Unknown.Invalid", "Value '{Value}' is invalid.");

        // Assert
        var error = Assert.Single(context.Errors);
        Assert.Equal("Value '{Value}' is invalid.", error.Description);
        Assert.NotNull(error.Metadata);
        Assert.Equal("Unknown", error.Metadata![ValidationMetadataKeys.PropertyName]);
    }

    [Fact]
    public void ToResult_NoErrors_ReturnsSuccess()
    {
        // Arrange
        var context = new ValidationContext();

        // Act
        var result = context.ToResult();

        // Assert
        Assert.False(result.IsError);
    }

    [Fact]
    public void ToResult_ValidationError_ReturnsCollectedErrors()
    {
        // Arrange
        var context = new ValidationContext();
        context.ValidationFailed("Name", "Name.Invalid", "Name is invalid.");

        // Act
        var result = context.ToResult();

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(context.Errors, result.Errors);
    }

    [Fact]
    public void ValidationFailed_NonEnglishCulture_FormatsNumbersInvariantly()
    {
        // Arrange
        var originalCulture = CultureInfo.CurrentCulture;
        var context = new ValidationContext();
        context.PropertyMetaData["Price"] = new() { [ValidationMetadataKeys.Value] = 12.5m };

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            // Act
            context.ValidationFailed("Price", "Price.Invalid", "Invalid price: {Value}.");

            // Assert
            Assert.Equal("Invalid price: 12.5.", Assert.Single(context.Errors).Description);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void ValidationFailed_MetadataChangedLater_PreservesErrorSnapshot()
    {
        // Arrange
        var context = new ValidationContext();
        context.PropertyMetaData["Name"] = new() { [ValidationMetadataKeys.Value] = "first" };
        context.ValidationFailed("Name", "Name.Invalid", "Invalid: {Value}.");

        // Act
        context.PropertyMetaData["Name"][ValidationMetadataKeys.Value] = "second";
        context.ValidationFailed("Name", "Name.Invalid", "Invalid: {Value}.");

        // Assert
        Assert.Equal("first", context.Errors[0].Metadata![ValidationMetadataKeys.Value]);
        Assert.Equal("Invalid: first.", context.Errors[0].Description);
        Assert.Equal("second", context.Errors[1].Metadata![ValidationMetadataKeys.Value]);
        Assert.Equal("Invalid: second.", context.Errors[1].Description);
    }

    [Fact]
    public void ValidationFailed_NullValueWithCharacterMask_FormatsEmptyValue()
    {
        // Arrange
        var context = CreateClassifiedContext('*');
        context.PropertyMetaData["Password"][ValidationMetadataKeys.Value] = null;

        // Act
        context.ValidationFailed("Password", "Password.Invalid", "Value '{Value}' is invalid.");

        // Assert
        var error = Assert.Single(context.Errors);
        Assert.Equal("Value '' is invalid.", error.Description);
        Assert.False(error.Metadata!.ContainsKey(ValidationMetadataKeys.Value));
    }

    private static ValidationContext CreateClassifiedContext(object classification)
    {
        var context = new ValidationContext();
        context.PropertyMetaData["Password"] = new()
        {
            [ValidationMetadataKeys.Value] = "original",
            [ValidationMetadataKeys.DataClassification] = classification
        };
        return context;
    }

    private sealed class TestServiceProvider : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }
}
