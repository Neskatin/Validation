using System.Text.RegularExpressions;

namespace SecureHive.Validation.Test;

public sealed partial class GeneratedValidationTests
{
    [Fact]
    public void Validate_AttributeAndCustomFailures_AggregatesFormattedErrors()
    {
        // Arrange
        var request = new CustomRequest();

        // Act
        var result = request.Validate();

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(["Validation.Required", "Custom.Invalid"], result.Errors.Select(static error => error.Code));
        Assert.Equal(["The User name field is required.", "User name rejected after 1 error."], result.Errors.Select(static error => error.Description));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("valid", false)]
    [InlineData("", true)]
    public void Validate_NestedObject_ValidatesPresentChild(string? name, bool expectedError)
    {
        // Arrange
        var request = new ParentRequest { Child = name is null ? null : new() { Name = name } };

        // Act
        var result = request.Validate();

        // Assert
        Assert.Equal(expectedError, result.IsError);
        if (expectedError)
        {
            var error = Assert.Single(result.Errors);
            Assert.Equal("Validation.Required", error.Code);
            Assert.Equal("Name", error.Metadata![ValidationMetadataKeys.PropertyName]);
        }
    }

    [Theory]
    [InlineData("secret", false)]
    [InlineData("different", true)]
    public void Validate_ComparisonTargetWithoutAttributes_ComparesPropertyValues(string confirmation, bool expectedError)
    {
        // Arrange
        var request = new ConfirmationRequest { Password = "secret", Confirmation = confirmation };

        // Act
        var result = request.Validate();

        // Assert
        Assert.Equal(expectedError, result.IsError);
        if (expectedError)
            Assert.Equal("Validation.Compare", Assert.Single(result.Errors).Code);
    }

    [Theory]
    [InlineData("ABC", false)]
    [InlineData("123", true)]
    public void Validate_RegexFactory_UsesFactoryOptionsAndNamedArguments(string value, bool expectedError)
    {
        // Arrange
        var request = new RegexRequest { Name = value };

        // Act
        var result = request.Validate();

        // Assert
        Assert.Equal(expectedError, result.IsError);
        if (expectedError)
        {
            var error = Assert.Single(result.Errors);
            Assert.Equal("Custom.Regex", error.Code);
            Assert.Equal("Name must match ^[a-z]+$.", error.Description);
        }
    }

    [Fact]
    public void Validate_RepeatedCalls_DoesNotRetainPreviousErrorsOrValues()
    {
        // Arrange
        var request = new ChildRequest();
        var first = request.Validate();
        request.Name = "valid";

        // Act
        var second = request.Validate();

        // Assert
        Assert.Single(first.Errors);
        Assert.False(second.IsError);
    }

    [Fact]
    public async Task ValidateAsync_NestedAsyncChild_PassesServicesAndCancellationAndAggregatesErrors()
    {
        // Arrange
        var services = new TestServiceProvider();
        var child = new AsyncChildRequest();
        var request = new AsyncParentRequest { Child = child, SynchronousChild = new() };
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var token = cancellation.Token;

        // Act
        var result = await request.ValidateAsync(services, token);

        // Assert
        Assert.True(result.IsError);
        Assert.Equal(["Async.Invalid", "Validation.Required", "Parent.Invalid"], result.Errors.Select(static error => error.Code));
        Assert.Same(services, child.ObservedServices);
        Assert.Equal(token, child.ObservedToken);
        Assert.Equal(3, request.ErrorsObservedByHook);
    }

    [Fact]
    public async Task ValidateAsync_NullChildren_SkipsNestedValidationAndRunsSynchronousHook()
    {
        // Arrange
        var request = new AsyncParentRequest();

        // Act
        var result = await request.ValidateAsync(new TestServiceProvider(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("Parent.Invalid", Assert.Single(result.Errors).Code);
        Assert.Equal(1, request.ErrorsObservedByHook);
    }

    [Fact]
    public async Task ValidateAsync_CanceledToken_PropagatesCancellationFromHook()
    {
        // Arrange
        var request = new AsyncChildRequest();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        // Act
        var exception = await Record.ExceptionAsync(() => request.ValidateAsync(new TestServiceProvider(), cancellation.Token));

        // Assert
        var canceled = Assert.IsAssignableFrom<OperationCanceledException>(exception);
        Assert.Equal(cancellation.Token, canceled.CancellationToken);
    }

    [Fact]
    public async Task ValidateAsync_NullServiceProvider_ThrowsArgumentNullException()
    {
        // Arrange
        var request = new AsyncChildRequest();

        // Act
        var exception = await Record.ExceptionAsync(() => request.ValidateAsync(null!, TestContext.Current.CancellationToken));

        // Assert
        Assert.Equal("serviceProvider", Assert.IsType<ArgumentNullException>(exception).ParamName);
    }

    [Fact]
    public async Task ValidateAsync_TaskHookWithoutToken_AwaitsCustomValidation()
    {
        // Arrange
        var request = new TaskRequest();

        // Act
        var result = await request.ValidateAsync(new TestServiceProvider(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("Task.Invalid", Assert.Single(result.Errors).Code);
    }

    [Theory]
    [InlineData("secret", true)]
    [InlineData("public", false)]
    public void Validate_DerivedAttributesWithClassification_UsesCustomMetadataAndMasksDescriptions(string value, bool expectedError)
    {
        // Arrange
        var request = new ClassifiedRequest { Label = value, Masked = value };

        // Act
        var result = request.Validate();

        // Assert
        Assert.Equal(expectedError, result.IsError);
        if (expectedError)
        {
            Assert.Equal(["Custom.Label", "Custom.Masked"], result.Errors.Select(static error => error.Code));
            Assert.Equal(["Label: Private is reserved.", "Masked: ****** is reserved."], result.Errors.Select(static error => error.Description));
            Assert.All(result.Errors, static error =>
            {
                Assert.Equal("secret", error.Metadata![ValidationMetadataKeys.Value]);
                Assert.DoesNotContain("secret", error.Description);
            });
        }
    }

    [ValidatableObject]
    private sealed partial class CustomRequest
    {
        [DisplayName("User name")]
        [Required]
        public string? Name { get; init; }

        [ValidationCustomization]
        private void ValidateCustom(ValidationContext context)
        {
            context.PropertyMetaData[nameof(Name)]["ErrorCount"] = context.Errors.Count;
            context.ValidationFailed(nameof(Name), "Custom.Invalid", "{DisplayName} rejected after {ErrorCount} error.");
        }
    }

    [ValidatableObject]
    private sealed partial class ParentRequest
    {
        public ChildRequest? Child { get; init; }
    }

    [ValidatableObject]
    private sealed partial class ChildRequest
    {
        [Required]
        public string? Name { get; set; }
    }

    [ValidatableObject]
    private sealed partial class ConfirmationRequest
    {
        [Compare(nameof(Password))]
        public string? Confirmation { get; init; }

        public string? Password { get; init; }
    }

    [ValidatableObject]
    private sealed partial class RegexRequest
    {
        [Regex(typeof(RegexRequest), nameof(CreateRegex), Code = "Custom.Regex", Description = "{DisplayName} must match {Pattern}.")]
        public string? Name { get; init; }

        private static Regex CreateRegex() => new("^[a-z]+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    [ValidatableObject]
    private sealed partial class AsyncParentRequest
    {
        public AsyncChildRequest? Child { get; init; }
        public ChildRequest? SynchronousChild { get; init; }
        public int ErrorsObservedByHook { get; private set; }

        [ValidationCustomization]
        private void ValidateCustom(ValidationContext context)
        {
            context.ValidationFailed("Parent", "Parent.Invalid", "Parent is invalid.");
            ErrorsObservedByHook = context.Errors.Count;
        }
    }

    [ValidatableObject]
    private sealed partial class AsyncChildRequest
    {
        public IServiceProvider? ObservedServices { get; private set; }
        public CancellationToken ObservedToken { get; private set; }

        [ValidationCustomization]
        private async ValueTask ValidateCustomAsync(ValidationContext context, CancellationToken cancellationToken)
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            ObservedServices = context.ServiceProvider;
            ObservedToken = cancellationToken;
            context.ValidationFailed("Child", "Async.Invalid", "Child is invalid.");
        }
    }

    [ValidatableObject]
    private sealed partial class TaskRequest
    {
        public string? Name { get; init; }

        [ValidationCustomization]
        private async Task ValidateCustomAsync(ValidationContext context)
        {
            await Task.Yield();
            if (Name is null)
                context.ValidationFailed(nameof(Name), "Task.Invalid", "Name is invalid.");
        }
    }

    [ValidatableObject]
    private sealed partial class ClassifiedRequest
    {
        [DisplayName("Label")]
        [DataClassification("Private")]
        [ReservedValue("secret", Code = "Custom.Label", Description = "{DisplayName}: {Value} {Reason}.")]
        public string? Label { get; init; }

        [DataClassification('*')]
        [ReservedValue("secret", Code = "Custom.Masked", Description = "{DisplayName}: {Value} {Reason}.")]
        public string? Masked { get; init; }
    }

    private sealed class ReservedValueAttribute(string reservedValue) : ValidationAttribute
    {
        public override void Validate<TPropertyType>(ValidationContext context, TPropertyType value, string propertyName)
        {
            if (Equals(value, reservedValue))
                context.ValidationFailed(propertyName, Code!, Description!);
        }

        public override void AddMetaData(Dictionary<string, object?> meta) => meta["Reason"] = "is reserved";
    }

    private sealed class TestServiceProvider : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }
}
