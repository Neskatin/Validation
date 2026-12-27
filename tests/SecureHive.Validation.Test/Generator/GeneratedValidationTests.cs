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

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void Validate_NarrowNumericDeniedValues_PreservesArgumentTypes(int value, bool expectedError)
    {
        // Arrange
        var request = new NarrowDeniedRequest
        {
            Byte = (byte)value,
            SByte = (sbyte)-value,
            Short = (short)-value,
            UShort = (ushort)value
        };

        // Act
        var result = request.Validate();

        // Assert
        Assert.Equal(expectedError, result.IsError);
        if (expectedError)
            Assert.Equal(4, result.Errors.Count);
    }

    [Theory]
    [InlineData(50, false)]
    [InlineData(101, true)]
    public void Validate_ShortRange_ComparesAgainstShortBounds(short value, bool expectedError)
    {
        // Arrange
        var request = new ShortRangeRequest { Value = value };

        // Act
        var result = request.Validate();

        // Assert
        Assert.Equal(expectedError, result.IsError);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("valid", false)]
    [InlineData("", true)]
    public void Validate_NullableStructChild_ValidatesPresentChild(string? name, bool expectedError)
    {
        // Arrange
        var request = new NullableStructParentRequest { Child = name is null ? null : new StructChild { Name = name } };

        // Act
        var result = request.Validate();

        // Assert
        Assert.Equal(expectedError, result.IsError);
        if (expectedError)
            Assert.Equal("Validation.Required", Assert.Single(result.Errors).Code);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ValidateAsync_NullableAsyncStructChild_ValidatesPresentChild(bool hasChild)
    {
        // Arrange
        var request = new NullableAsyncStructParentRequest { Child = hasChild ? new AsyncStructChild() : null };

        // Act
        var result = await request.ValidateAsync(new TestServiceProvider(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(hasChild, result.IsError);
        if (hasChild)
            Assert.Equal("AsyncStruct.Invalid", Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void Validate_InheritedProperties_ValidatesBaseRulesBeforeDerivedRules()
    {
        // Arrange
        var request = new DerivedRequest { InheritedCode = "123", Confirmation = "different" };

        // Act
        var result = request.Validate();

        // Assert
        Assert.Equal(
            ["InheritedName", "InheritedCode", "Confirmation"],
            result.Errors.Select(static error => error.Metadata![ValidationMetadataKeys.PropertyName])
        );
    }

    [Fact]
    public void Validate_ValidInheritedProperties_ReturnsSuccess()
    {
        // Arrange
        var request = new DerivedRequest { InheritedName = "name", InheritedCode = "abc", Confirmation = "name" };

        // Act
        var result = request.Validate();

        // Assert
        Assert.False(result.IsError);
    }

    [Fact]
    public void Validate_OverriddenAndHiddenProperties_ValidatesEachPropertyOnce()
    {
        // Arrange
        var request = new OverridingRequest();

        // Act
        var result = request.Validate();

        // Assert
        Assert.Equal(
            ["Validation.Required", "Custom.Redeclared"],
            result.Errors.Select(static error => error.Code)
        );
        Assert.Equal("The Base label field is required.", result.Errors[0].Description);
    }

    [Fact]
    public async Task ValidateAsync_InheritedAsyncChild_PropagatesAsyncValidationToParent()
    {
        // Arrange
        var request = new InheritedAsyncParentRequest { Request = new() { Child = new() } };

        // Act
        var result = await request.ValidateAsync(new TestServiceProvider(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("Async.Invalid", Assert.Single(result.Errors).Code);
    }

    [ValidatableObject]
    private sealed partial class NarrowDeniedRequest
    {
        [DeniedValues((byte)1)]
        public byte Byte { get; init; }

        [DeniedValues((sbyte)-1)]
        public sbyte SByte { get; init; }

        [DeniedValues((short)-1)]
        public short Short { get; init; }

        [DeniedValues((ushort)1)]
        public ushort UShort { get; init; }
    }

    [ValidatableObject]
    private sealed partial class ShortRangeRequest
    {
        [Range((short)0, (short)100)]
        public short Value { get; init; }
    }

    [ValidatableObject]
    private sealed partial class NullableStructParentRequest
    {
        public StructChild? Child { get; init; }
    }

    [ValidatableObject]
    private partial struct StructChild
    {
        [Required]
        public string? Name { get; init; }
    }

    [ValidatableObject]
    private sealed partial class NullableAsyncStructParentRequest
    {
        public AsyncStructChild? Child { get; init; }
    }

    [ValidatableObject]
    private partial struct AsyncStructChild
    {
        public string? Name { get; init; }

        [ValidationCustomization]
        private readonly Task ValidateCustomAsync(ValidationContext context)
        {
            if (Name is null)
                context.ValidationFailed("Child", "AsyncStruct.Invalid", "Child is invalid.");
            return Task.CompletedTask;
        }
    }

    private abstract class BaseRequest
    {
        [Required]
        public string? InheritedName { get; init; }

        [Regex(typeof(BaseRequest), nameof(CreateCodeRegex))]
        public string? InheritedCode { get; init; }

        protected static Regex CreateCodeRegex() => new("^[a-z]+$", RegexOptions.CultureInvariant);
    }

    [ValidatableObject]
    private sealed partial class DerivedRequest : BaseRequest
    {
        [Compare(nameof(InheritedName))]
        public string? Confirmation { get; init; }
    }

    private abstract class VirtualRequest
    {
        [DisplayName("Base label")]
        [Required]
        public virtual string? Inherited { get; init; }

        [Required(Code = "Custom.Base")]
        public virtual string? Redeclared { get; init; }

        [Required]
        public string? Hidden { get; init; }
    }

    [ValidatableObject]
    private sealed partial class OverridingRequest : VirtualRequest
    {
        public override string? Inherited { get; init; }

        [Required(Code = "Custom.Redeclared")]
        public override string? Redeclared { get; init; }

        public new string? Hidden { get; init; }
    }

    private abstract class AsyncBaseRequest
    {
        public AsyncChildRequest? Child { get; init; }
    }

    [ValidatableObject]
    private sealed partial class InheritedAsyncRequest : AsyncBaseRequest;

    [ValidatableObject]
    private sealed partial class InheritedAsyncParentRequest
    {
        public InheritedAsyncRequest? Request { get; init; }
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
