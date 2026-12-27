using System.Globalization;
using System.Net.Mime;
using System.Resources;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace SecureHive.Validation.AspNetCore.IntegrationTest;

public sealed class MinimalApiValidationTests
{
    [Fact]
    public void Validate_LocalizedDisplayName_PreservesEnglishMonitoringErrors()
    {
        // Arrange
        var request = new LocalizedDisplayNameRequest();

        // Act
        var errors = request.Validate().Errors;

        // Assert
        Assert.Equal(["User name is required.", "User name is required (fallback)."], errors.Select(static error => error.Description));
        Assert.Equal("Registration.Name.Required", errors[0].Code);
        Assert.Equal("User name", errors[0].Metadata![ValidationMetadataKeys.DisplayName]);
        Assert.Equal("Registration.UserName", errors[0].Metadata![ValidationMetadataKeys.DisplayNameResourceKey]);
        Assert.False(errors[1].Metadata!.ContainsKey("ResourceKey"));
    }

    [Fact]
    public async Task Endpoint_LiteralAndMissingDisplayNameKeys_PreservesEnglishNames()
    {
        // Arrange
        using var serviceProvider = CreateServiceProvider(services => services.AddSecureHiveValidation(typeof(ValidationMessages)));
        var endpoints = CreateEndpointRouteBuilder(serviceProvider);
        endpoints.MapPost("/requests", (DisplayNameFallbackRequest request) => TypedResults.NoContent());

        // Act
        var response = await InvokePostAsync(endpoints, new DisplayNameFallbackRequest(), TestContext.Current.CancellationToken, "de");

        // Assert
        Assert.Equal(["Registration.UserName ist erforderlich."], GetValidationErrors(response.Body, "StandardName"));
        Assert.Equal(["User name ist erforderlich."], GetValidationErrors(response.Body, "MissingKeyName"));
        Assert.Equal(["Registration.UserName ist erforderlich."], GetValidationErrors(response.Body, "NoKeyName"));
    }

    [Fact]
    public async Task Endpoint_CustomValidationWithResourceKeys_TranslatesResponseAndPreservesEnglishError()
    {
        // Arrange
        using var serviceProvider = CreateServiceProvider(services => services.AddSecureHiveValidation(typeof(ValidationMessages)));
        var endpoints = CreateEndpointRouteBuilder(serviceProvider);
        endpoints.MapPost("/requests", (CustomLocalizedRequest request) => TypedResults.NoContent());
        var original = Assert.Single(new CustomLocalizedRequest().Validate().Errors);

        // Act
        var response = await InvokePostAsync(endpoints, new CustomLocalizedRequest(), TestContext.Current.CancellationToken, "de");

        // Assert
        Assert.Equal(["Benutzername ist erforderlich."], GetValidationErrors(response.Body, "Name"));
        Assert.Equal("User name is required.", original.Description);
        Assert.Equal("Registration.Name.Required", original.Code);
    }

    [Theory]
    [InlineData("de-CH", "Benutzername ist erforderlich.", "Benutzername is required (fallback).")]
    [InlineData(null, "User name is required.", "User name is required (fallback).")]
    [InlineData("fr", "User name is required.", "User name is required (fallback).")]
    public async Task Endpoint_DisplayNameResourceKey_ReturnsLocalizedDisplayName(string? language, string expected, string expectedFallback)
    {
        // Arrange
        using var serviceProvider = CreateServiceProvider(services => services.AddSecureHiveValidation(typeof(ValidationMessages)));
        var endpoints = CreateEndpointRouteBuilder(serviceProvider);
        endpoints.MapPost("/requests", (LocalizedDisplayNameRequest request) => TypedResults.NoContent());

        // Act
        var response = await InvokePostAsync(endpoints, new LocalizedDisplayNameRequest(), TestContext.Current.CancellationToken, language);

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        Assert.Equal([expected, expectedFallback], GetValidationErrors(response.Body, nameof(LocalizedDisplayNameRequest.Name)));
    }

    [Fact]
    public async Task Endpoint_DisplayNameWithoutResources_ReturnsOriginalDisplayName()
    {
        // Arrange
        using var serviceProvider = CreateServiceProvider();
        var endpoints = CreateEndpointRouteBuilder(serviceProvider);
        endpoints.MapPost("/requests", (LocalizedDisplayNameRequest request) => TypedResults.NoContent());

        // Act
        var response = await InvokePostAsync(endpoints, new LocalizedDisplayNameRequest(), TestContext.Current.CancellationToken, "de");

        // Assert
        Assert.Equal(
            ["User name is required.", "User name is required (fallback)."],
            GetValidationErrors(response.Body, nameof(LocalizedDisplayNameRequest.Name))
        );
    }

    [Theory]
    [InlineData("de-CH", "Name ist erforderlich.")]
    [InlineData("fr;q=0.2,de-CH;q=0.9", "Name ist erforderlich.")]
    [InlineData("de;q=0,fr", "Name is required (resource).")]
    [InlineData(null, "Name is required (resource).")]
    [InlineData("*", "Name is required (resource).")]
    [InlineData("not a valid header!", "Name is required (resource).")]
    public async Task Endpoint_LanguageHeader_ReturnsLocalizedErrorWithoutChangingCulture(string? language, string expected)
    {
        // Arrange
        using var serviceProvider = CreateServiceProvider(services => services.AddSecureHiveValidation(typeof(ValidationMessages)));
        var endpoints = CreateEndpointRouteBuilder(serviceProvider);
        endpoints.MapPost("/requests", (SynchronousRequest request) => TypedResults.NoContent());
        var culture = CultureInfo.CurrentCulture;
        var uiCulture = CultureInfo.CurrentUICulture;

        // Act
        var response = await InvokePostAsync(endpoints, new SynchronousRequest(), TestContext.Current.CancellationToken, language);

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        Assert.Equal([expected], GetValidationErrors(response.Body, nameof(SynchronousRequest.Name)));
        Assert.Same(culture, CultureInfo.CurrentCulture);
        Assert.Same(uiCulture, CultureInfo.CurrentUICulture);
    }

    [Fact]
    public async Task Endpoint_ResourceManagerWithMissingKey_ReturnsOriginalDescription()
    {
        // Arrange
        using var serviceProvider = CreateServiceProvider(services =>
        {
            services.AddSingleton(new AsynchronousValidationRule());
            services.AddSecureHiveValidation(new ResourceManager(typeof(ValidationMessages)));
        });
        var endpoints = CreateEndpointRouteBuilder(serviceProvider);
        endpoints.MapPost("/requests", (AsynchronousRequest request) => TypedResults.NoContent());

        // Act
        var response = await InvokePostAsync(endpoints, new AsynchronousRequest(), TestContext.Current.CancellationToken, "fr");

        // Assert
        Assert.Equal(["Name is unavailable."], GetValidationErrors(response.Body, nameof(AsynchronousRequest.Name)));
    }

    [Fact]
    public async Task Endpoint_LocalizedAsynchronousValidation_PreservesCultureDuringValidation()
    {
        // Arrange
        var rule = new AsynchronousValidationRule();
        using var serviceProvider = CreateServiceProvider(services =>
        {
            services.AddSingleton(rule);
            services.AddSecureHiveValidation(new ResourceManager(typeof(ValidationMessages)));
        });
        var endpoints = CreateEndpointRouteBuilder(serviceProvider);
        endpoints.MapPost("/requests", (AsynchronousRequest request) => TypedResults.NoContent());
        var culture = CultureInfo.CurrentCulture;
        var uiCulture = CultureInfo.CurrentUICulture;

        // Act
        var german = await InvokePostAsync(endpoints, new AsynchronousRequest(), TestContext.Current.CancellationToken, "de");
        var germanCulture = rule.Culture;
        var germanUICulture = rule.UICulture;
        var neutral = await InvokePostAsync(endpoints, new AsynchronousRequest(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["Name ist nicht verfügbar."], GetValidationErrors(german.Body, nameof(AsynchronousRequest.Name)));
        Assert.Equal(["Name is unavailable."], GetValidationErrors(neutral.Body, nameof(AsynchronousRequest.Name)));
        Assert.Same(culture, germanCulture);
        Assert.Same(uiCulture, germanUICulture);
        Assert.Same(culture, rule.Culture);
        Assert.Same(uiCulture, rule.UICulture);
    }

    [Fact]
    public void AddSecureHiveValidation_NullResourceType_ThrowsArgumentNullException()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var exception = Record.Exception(() => services.AddSecureHiveValidation((Type)null!));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }

    [Fact]
    public void AddSecureHiveValidation_NullResourceManager_ThrowsArgumentNullException()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var exception = Record.Exception(() => services.AddSecureHiveValidation((ResourceManager)null!));

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }

    [Fact]
    public void AddSecureHiveValidation_NullServices_ThrowsArgumentNullException()
    {
        // Arrange
        IServiceCollection services = null!;

        // Act
        var exception = Record.Exception(() => services.AddSecureHiveValidation());

        // Assert
        Assert.IsType<ArgumentNullException>(exception);
    }

    [Fact]
    public async Task Endpoint_InvalidSynchronousObject_ReturnsValidationProblem()
    {
        // Arrange
        using var serviceProvider = CreateServiceProvider();
        var endpointRouteBuilder = CreateEndpointRouteBuilder(serviceProvider);
        var handlerInvoked = false;

        endpointRouteBuilder.MapPost("/requests", (SynchronousRequest request) =>
        {
            handlerInvoked = true;
            return TypedResults.NoContent();
        });

        // Act
        var response = await InvokePostAsync(
            endpointRouteBuilder,
            new SynchronousRequest(),
            TestContext.Current.CancellationToken
        );

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        Assert.StartsWith(MediaTypeNames.Application.Json, response.ContentType);
        Assert.False(handlerInvoked);
        Assert.Equal(
            ["Name is required."],
            GetValidationErrors(response.Body, nameof(SynchronousRequest.Name))
        );
    }

    [Fact]
    public async Task Endpoint_ValidSynchronousObject_InvokesHandler()
    {
        // Arrange
        using var serviceProvider = CreateServiceProvider();
        var endpointRouteBuilder = CreateEndpointRouteBuilder(serviceProvider);
        var handlerInvoked = false;

        endpointRouteBuilder.MapPost("/requests", (SynchronousRequest request) =>
        {
            handlerInvoked = true;
            return TypedResults.NoContent();
        });

        var request = new SynchronousRequest
        {
            Name = "Valid name"
        };

        // Act
        var response = await InvokePostAsync(
            endpointRouteBuilder,
            request,
            TestContext.Current.CancellationToken
        );

        // Assert
        Assert.Equal(StatusCodes.Status204NoContent, response.StatusCode);
        Assert.True(handlerInvoked);
    }

    [Fact]
    public async Task Endpoint_InvalidAsynchronousObject_UsesRequestServicesAndCancellation()
    {
        // Arrange
        var validationRule = new AsynchronousValidationRule();
        using var serviceProvider = CreateServiceProvider(services => services.AddSingleton(validationRule));
        var endpointRouteBuilder = CreateEndpointRouteBuilder(serviceProvider);
        var handlerInvoked = false;

        endpointRouteBuilder.MapPost("/requests", (AsynchronousRequest request) =>
        {
            handlerInvoked = true;
            return TypedResults.NoContent();
        });

        using var cancellationTokenSource = new CancellationTokenSource();
        var request = new AsynchronousRequest
        {
            Name = "Unavailable name"
        };

        // Act
        var response = await InvokePostAsync(
            endpointRouteBuilder,
            request,
            cancellationTokenSource.Token
        );

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        Assert.False(handlerInvoked);
        Assert.True(validationRule.WasCalled);
        Assert.Equal(cancellationTokenSource.Token, validationRule.CancellationToken);
        Assert.Equal(
            ["Name is unavailable."],
            GetValidationErrors(response.Body, nameof(AsynchronousRequest.Name))
        );
    }

    [Fact]
    public async Task Endpoint_ValidationDisabled_InvokesHandler()
    {
        // Arrange
        using var serviceProvider = CreateServiceProvider();
        var endpointRouteBuilder = CreateEndpointRouteBuilder(serviceProvider);
        var handlerInvoked = false;

        endpointRouteBuilder.MapPost("/requests", (SynchronousRequest request) =>
        {
            handlerInvoked = true;
            return TypedResults.NoContent();
        }).DisableValidation();

        // Act
        var response = await InvokePostAsync(
            endpointRouteBuilder,
            new SynchronousRequest(),
            TestContext.Current.CancellationToken
        );

        // Assert
        Assert.Equal(StatusCodes.Status204NoContent, response.StatusCode);
        Assert.True(handlerInvoked);
    }

    [Fact]
    public async Task Endpoint_InvalidObjectCollection_ReturnsIndexedValidationProblem()
    {
        // Arrange
        using var serviceProvider = CreateServiceProvider();
        var endpointRouteBuilder = CreateEndpointRouteBuilder(serviceProvider);
        var handlerInvoked = false;

        endpointRouteBuilder.MapPost("/requests", (List<SynchronousRequest> requests) =>
        {
            handlerInvoked = true;
            return TypedResults.NoContent();
        });

        // Act
        var response = await InvokePostAsync(
            endpointRouteBuilder,
            new List<SynchronousRequest> { new() },
            TestContext.Current.CancellationToken
        );

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        Assert.False(handlerInvoked);
        Assert.Equal(
            ["Name is required."],
            GetValidationErrors(response.Body, "requests[0].Name")
        );
    }

    [Fact]
    public async Task Endpoint_ValidAsynchronousObject_InvokesHandler()
    {
        // Arrange
        var rule = new AsynchronousValidationRule { IsAvailable = true };
        using var services = CreateServiceProvider(collection => collection.AddSingleton(rule));
        var endpoints = CreateEndpointRouteBuilder(services);
        var handlerInvoked = false;
        endpoints.MapPost("/requests", (AsynchronousRequest request) =>
        {
            handlerInvoked = true;
            return TypedResults.NoContent();
        });

        // Act
        var response = await InvokePostAsync(endpoints, new AsynchronousRequest(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(StatusCodes.Status204NoContent, response.StatusCode);
        Assert.True(rule.WasCalled);
        Assert.True(handlerInvoked);
    }

    [Fact]
    public async Task Endpoint_BothValidationInterfaces_UsesAsynchronousValidation()
    {
        // Arrange
        using var services = CreateServiceProvider();
        var endpoints = CreateEndpointRouteBuilder(services);
        var handlerInvoked = false;
        endpoints.MapPost("/requests", (DualValidationRequest request) =>
        {
            handlerInvoked = true;
            return TypedResults.NoContent();
        });

        // Act
        var response = await InvokePostAsync(endpoints, new DualValidationRequest(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(StatusCodes.Status204NoContent, response.StatusCode);
        Assert.True(handlerInvoked);
    }

    [Fact]
    public async Task Endpoint_MixedCollection_PreservesIndexesAndCollectsAllFailures()
    {
        // Arrange
        using var services = CreateServiceProvider();
        var endpoints = CreateEndpointRouteBuilder(services);
        endpoints.MapPost("/requests", (List<SynchronousRequest> requests) => TypedResults.NoContent());
        var requests = new List<SynchronousRequest> { new() { Name = "valid" }, new(), new() };

        // Act
        var response = await InvokePostAsync(endpoints, requests, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        Assert.Equal(["Name is required."], GetValidationErrors(response.Body, "requests[1].Name"));
        Assert.Equal(["Name is required."], GetValidationErrors(response.Body, "requests[2].Name"));
        using var document = JsonDocument.Parse(response.Body);
        Assert.Equal(2, document.RootElement.GetProperty("errors").EnumerateObject().Count());
    }

    [Fact]
    public async Task Endpoint_ValidCollection_InvokesHandler()
    {
        // Arrange
        using var services = CreateServiceProvider();
        var endpoints = CreateEndpointRouteBuilder(services);
        var handlerInvoked = false;
        endpoints.MapPost("/requests", (List<SynchronousRequest> requests) =>
        {
            handlerInvoked = true;
            return TypedResults.NoContent();
        });
        var requests = new List<SynchronousRequest> { new() { Name = "valid" } };

        // Act
        var response = await InvokePostAsync(endpoints, requests, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(StatusCodes.Status204NoContent, response.StatusCode);
        Assert.True(handlerInvoked);
    }

    [Fact]
    public async Task Endpoint_ErrorsWithoutPropertyMetadata_UsesCollectionItemPath()
    {
        // Arrange
        using var services = CreateServiceProvider();
        var endpoints = CreateEndpointRouteBuilder(services);
        endpoints.MapPost("/requests", (List<ObjectErrorRequest> requests) => TypedResults.NoContent());

        // Act
        var response = await InvokePostAsync(endpoints, new List<ObjectErrorRequest> { new() }, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        Assert.Equal(["First object error.", "Second object error."], GetValidationErrors(response.Body, "requests[0]"));
    }

    private static ServiceProvider CreateServiceProvider(Action<IServiceCollection>? configureServices = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSecureHiveValidation();
        configureServices?.Invoke(services);

        return services.BuildServiceProvider();
    }

    private static TestEndpointRouteBuilder CreateEndpointRouteBuilder(IServiceProvider serviceProvider) => new(new ApplicationBuilder(serviceProvider));

    private static async Task<TestResponse> InvokePostAsync<TRequest>(
        TestEndpointRouteBuilder endpointRouteBuilder,
        TRequest request,
        CancellationToken cancellationToken,
        string? language = null
    )
    {
        var dataSource = Assert.Single(endpointRouteBuilder.DataSources);
        var endpoint = Assert.Single(dataSource.Endpoints);
        var requestBody = JsonSerializer.SerializeToUtf8Bytes(request, JsonSerializerOptions.Web);

        await using var requestStream = new MemoryStream(requestBody);
        await using var responseStream = new MemoryStream();

        var httpContext = new DefaultHttpContext
        {
            RequestServices = endpointRouteBuilder.ServiceProvider,
            RequestAborted = cancellationToken
        };

        httpContext.Features.Set<IHttpRequestBodyDetectionFeature>(RequestBodyDetectionFeature.Instance);
        httpContext.Request.Method = HttpMethods.Post;
        httpContext.Request.ContentType = MediaTypeNames.Application.Json;
        httpContext.Request.ContentLength = requestBody.Length;
        httpContext.Request.Body = requestStream;
        httpContext.Response.Body = responseStream;
        httpContext.Request.Headers.AcceptLanguage = language;

        var accessor = httpContext.RequestServices.GetService<IHttpContextAccessor>();
        accessor?.HttpContext = httpContext;

        try
        {
            await endpoint.RequestDelegate!(httpContext);
        }
        finally
        {
            accessor?.HttpContext = null;
        }

        responseStream.Position = 0;
        using var reader = new StreamReader(responseStream);
        var responseBody = await reader.ReadToEndAsync(cancellationToken);

        return new(
            httpContext.Response.StatusCode,
            httpContext.Response.ContentType,
            responseBody
        );
    }

    private static string[] GetValidationErrors(string responseBody, string propertyName)
    {
        using var document = JsonDocument.Parse(responseBody);
        var errors = document.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty(propertyName, out var propertyErrors), responseBody);

        return propertyErrors
            .EnumerateArray()
            .Select(static element => element.GetString()!)
            .ToArray();
    }

    private sealed record TestResponse(int StatusCode, string? ContentType, string Body);

    private sealed class RequestBodyDetectionFeature : IHttpRequestBodyDetectionFeature
    {
        public static RequestBodyDetectionFeature Instance { get; } = new();

        public bool CanHaveBody => true;
    }

    private sealed class TestEndpointRouteBuilder(IApplicationBuilder applicationBuilder) : IEndpointRouteBuilder
    {
        public IServiceProvider ServiceProvider => applicationBuilder.ApplicationServices;

        public ICollection<EndpointDataSource> DataSources { get; } = [];

        public IApplicationBuilder CreateApplicationBuilder() => applicationBuilder.New();
    }
}

[ValidatableObject]
internal sealed partial class DisplayNameFallbackRequest
{
    [System.ComponentModel.DisplayName("Registration.UserName")]
    [Required(Code = "Registration.Name.Required")]
    public string? StandardName { get; init; }

    [DisplayName("User name", ResourceKey = "Missing.DisplayName")]
    [Required(Code = "Registration.Name.Required")]
    public string? MissingKeyName { get; init; }

    [DisplayName("Registration.UserName")]
    [Required(Code = "Registration.Name.Required")]
    public string? NoKeyName { get; init; }
}

[ValidatableObject]
internal sealed partial class CustomLocalizedRequest
{
    [DisplayName("User name", ResourceKey = "Registration.UserName")]
    public string? Name { get; init; }

    [ValidationCustomization]
    private void ValidateName(ValidationContext context) => context.ValidationFailed(nameof(Name), "Registration.Name.Required", "{DisplayName} is required.");
}

[ValidatableObject]
internal sealed partial class LocalizedDisplayNameRequest
{
    [DisplayName("User name", ResourceKey = "Registration.UserName")]
    [Required(Code = "Registration.Name.Required", Description = "{DisplayName} is required.")]
    [Required(Code = "Registration.Name.Missing", Description = "{DisplayName} is required (fallback).")]
    public string? Name { get; init; }
}

[ValidatableObject]
internal sealed partial class SynchronousRequest
{
    [Required(Description = "Name is required.")]
    public string? Name { get; init; }
}

[ValidatableObject]
internal sealed partial class AsynchronousRequest
{
    public string? Name { get; init; }

    [ValidationCustomization]
    private async ValueTask ValidateNameAsync(
        ValidationContext context,
        CancellationToken cancellationToken
    )
    {
        var validationRule = context.ServiceProvider!.GetRequiredService<AsynchronousValidationRule>();

        if (!await validationRule.IsAvailableAsync(cancellationToken))
        {
            context.ValidationFailed(
                nameof(Name),
                "Request.Name.Unavailable",
                "Name is unavailable."
            );
        }
    }
}

internal sealed class AsynchronousValidationRule
{
    public bool IsAvailable { get; init; }

    public CultureInfo? Culture { get; private set; }

    public CultureInfo? UICulture { get; private set; }

    public bool WasCalled { get; private set; }

    public CancellationToken CancellationToken { get; private set; }

    public Task<bool> IsAvailableAsync(CancellationToken cancellationToken)
    {
        WasCalled = true;
        Culture = CultureInfo.CurrentCulture;
        UICulture = CultureInfo.CurrentUICulture;
        CancellationToken = cancellationToken;
        return Task.FromResult(IsAvailable);
    }
}

internal sealed class DualValidationRequest : IValidatableObject, IAsyncValidatableObject
{
    public ErrorOr.ErrorOr<ErrorOr.Success> Validate() => throw new InvalidOperationException("Async validation must take precedence.");

    public Task<ErrorOr.ErrorOr<ErrorOr.Success>> ValidateAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
        => Task.FromResult<ErrorOr.ErrorOr<ErrorOr.Success>>(ErrorOr.Result.Success);
}

internal sealed class ObjectErrorRequest : IValidatableObject
{
    public ErrorOr.ErrorOr<ErrorOr.Success> Validate() => new List<ErrorOr.Error>
    {
        ErrorOr.Error.Validation("Object.First", "First object error."),
        ErrorOr.Error.Validation("Object.Second", "Second object error.", new Dictionary<string, object>
        {
            [ValidationMetadataKeys.PropertyName] = string.Empty
        })
    };
}
