# SecureHive.Validation

[![PR Validation](https://github.com/Neskatin/Validation/actions/workflows/pr.yml/badge.svg)](https://github.com/Neskatin/Validation/actions/workflows/pr.yml)
[![Nightly](https://github.com/Neskatin/Validation/actions/workflows/nightly.yml/badge.svg)](https://github.com/Neskatin/Validation/actions/workflows/nightly.yml)
[![Deployment](https://github.com/Neskatin/Validation/actions/workflows/deployment.yml/badge.svg)](https://github.com/Neskatin/Validation/actions/workflows/deployment.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

Source-generated object validation for .NET 11 applications. Declare rules on your models, call the generated validator, and receive structured errors through `SecureHive.ErrorOr`. An optional ASP.NET Core package validates Minimal API requests automatically and translates validation messages using `.resx` resources.

The generator emits direct calls to validation rules and nested validators at compile time. Standalone object validation requires no service registration.

## Contents

- [Installation](#installation)
- [Quick start](#quick-start)
- [Validation attributes](#validation-attributes)
- [Nested objects and collections](#nested-objects-and-collections)
- [Minimal APIs](#minimal-apis)
- [Translating validation errors](#translating-validation-errors)
- [Custom validation](#custom-validation)
- [Error descriptions and metadata](#error-descriptions-and-metadata)
- [Sensitive values](#sensitive-values)
- [Custom validation attributes](#custom-validation-attributes)
- [Samples and troubleshooting](#samples-and-troubleshooting)
- [Development](#development)

## Installation

For object validation in a class library, console application, or service:

```bash
dotnet add package SecureHive.Validation
```

For automatic validation in an ASP.NET Core Minimal API application:

```bash
dotnet add package SecureHive.Validation.AspNetCore
```

The ASP.NET Core package depends on the core package. The core package includes the source generator and the `SecureHive.ErrorOr` dependency; no separate generator installation is needed. Both runtime packages target `net11.0`.

All validation attributes in this guide belong to `SecureHive.Validation`. They are separate from the similarly named attributes in `System.ComponentModel.DataAnnotations`. If you import both namespaces, qualify the attributes or use aliases.

## Quick start

Mark a partial type with `[ValidatableObject]` and add validation attributes to properties. The generated type implements `SecureHive.Validation.IValidatableObject` and exposes `Validate()`:

```csharp
using SecureHive.Validation;

var user = new User { Name = "Ada", Age = 16 };
var result = user.Validate();

if (result.IsError)
{
    foreach (var error in result.Errors)
    {
        Console.WriteLine($"{error.Code}: {error.Description}");
    }

    return;
}

Console.WriteLine("The user is valid.");

[ValidatableObject]
public partial class User
{
    [Required]
    [Length(3, 100)]
    public string? Name { get; set; }

    [Range(18, 120)]
    public int Age { get; set; }
}
```

`Validate()` returns `ErrorOr<Success>` from `SecureHive.ErrorOr`. Check `IsError` before accessing `Errors`. Each error includes a `Code`, a formatted `Description`, and property metadata. Validation accumulates failures across rules, nested objects, and custom validation; it does not stop at the first failure.

Keep validated types `partial`; enclosing types must also be `partial` if the validated type is nested inside another type.

## Validation attributes

Every validation attribute accepts optional `Code` and `Description` properties. Unless overridden, the error code is `Validation.` followed by the attribute name without the `Attribute` suffix, such as `Validation.Required`.

| Attribute example                     | Validates                                                                                         |
|---------------------------------------|---------------------------------------------------------------------------------------------------|
| `[Required]`                          | Rejects `null`, empty or whitespace strings, empty enumerables, and the property's default value. |
| `[Length(3, 100)]`                    | String length or collection/enumerable count, with inclusive bounds.                              |
| `[Range(18, 120)]`                    | A comparable value between inclusive bounds.                                                      |
| `[GreaterThan(0)]`                    | A comparable value strictly above the minimum.                                                    |
| `[GreaterThanOrEqualTo(0)]`           | A comparable value at or above the minimum.                                                       |
| `[LessThan(100)]`                     | A comparable value strictly below the maximum.                                                    |
| `[LessThanOrEqualTo(100)]`            | A comparable value at or below the maximum.                                                       |
| `[AllowedValues("reader", "editor")]` | Membership in the supplied values.                                                                |
| `[DeniedValues("admin", "root")]`     | Exclusion from the supplied values.                                                               |
| `[Compare(nameof(Password))]`         | Equality with another property on the same type.                                                  |
| `[Regex("^[A-Z]{2}$")]`               | A string matching a regular expression.                                                           |
| `[Base64String]`                      | A string accepted by `Convert.FromBase64String`.                                                  |
| `[IsInEnum]`                          | A defined enum value, or a `[Flags]` combination containing only defined bits.                    |

`Length`, range and bound comparisons, `Regex`, `Base64String`, and `IsInEnum` accept `null`; combine them with `[Required]` if a value must be present. `AllowedValues` and `DeniedValues` treat `null` like any other list value. `Compare` evaluates the two values, including `null`.

`[Required(AllowEmptyStrings = true)]` accepts empty and whitespace strings. `[Required(AllowDefault = true)]` accepts default values such as `0` for an `int` or `false` for a `bool`. Neither option permits `null` or an empty collection. Nullable annotations and the C# `required` keyword do not add validation rules automatically.

Use bounds of a compatible type: for example, `[Range(0L, 100L)]` for a `long` property. The validators do not automatically convert numeric types. Allowed and denied values use equality, including type and string case.

### Comparing properties

`Compare` defaults to equality. Use `CompareType.NotEqual`, `Greater`, `GreaterOrEqual`, `Less`, or `LessOrEqual` for other comparisons:

```csharp
using SecureHive.Validation;

[ValidatableObject]
public partial class BookingRequest
{
    public DateTime StartsAt { get; init; }

    [Compare(nameof(StartsAt), CompareType.Greater,
        Description = "{DisplayName} must be after {OtherProperty}.")]
    public DateTime EndsAt { get; init; }
}
```

### Using a generated regular expression

For a reusable regex, pass the declaring type and a static, parameterless factory method. The factory must return `System.Text.RegularExpressions.Regex` and be accessible from the validated type:

```csharp
using System.Text.RegularExpressions;
using SecureHive.Validation;

[ValidatableObject]
public partial class ProductRequest
{
    [Required]
    [Regex(typeof(ProductRequest), nameof(ProductCodeRegex))]
    public string? Code { get; init; }

    [GeneratedRegex("^[A-Z]{2}-[0-9]{4}$", RegexOptions.CultureInvariant)]
    private static partial Regex ProductCodeRegex();
}
```

The type-and-method constructor is intended for source generation. To construct a `RegexAttribute` yourself at runtime, pass a regex instance or pattern instead.

## Nested objects and collections

Properties whose declared types are validatable objects are validated automatically:

```csharp
using SecureHive.Validation;

[ValidatableObject]
public partial class CreateOrderRequest
{
    [Required]
    public ShippingAddress? Address { get; init; }
}

[ValidatableObject]
public partial class ShippingAddress
{
    [Required]
    public string? City { get; init; }
}
```

Calling `request.Validate()` also validates a non-null `Address`. A null nested object is skipped, so add `[Required]` to reject it, even for a property declared as non-nullable. Child errors are merged into the result with their original property names: a failed `City` rule reports `City`, without an `Address.` prefix.

If a nested object requires asynchronous validation, its parent also exposes `ValidateAsync(IServiceProvider, CancellationToken)` instead of `Validate()`. This propagates through nested validatable properties.

Standalone generated validators do not automatically traverse items in collection properties. Attributes such as `[Required]` and `[Length]` validate the collection itself; validate its items in custom validation if needed. The Minimal API integration also supports collection endpoint parameters and validates their items through ASP.NET Core's validation pipeline.

## Minimal APIs

Install `SecureHive.Validation.AspNetCore`, then register the integration once and map validatable request types directly. The core package has no ASP.NET Core dependency:

```csharp
using SecureHive.Validation;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSecureHiveValidation();

var app = builder.Build();

app.MapPost("/users", (CreateUserRequest request) =>
    TypedResults.Ok(request));

app.Run();

[ValidatableObject]
public partial class CreateUserRequest
{
    [Required(Description = "Name is required.")]
    public string? Name { get; init; }
}
```

Invalid endpoint parameters short-circuit the handler and return the standard Minimal API validation response with status `400`:

```json
{
  "title": "One or more validation errors occurred.",
  "errors": {
    "Name": [
      "Name is required."
    ]
  }
}
```

Types implementing `IAsyncValidatableObject` receive the request service provider and `HttpContext.RequestAborted`. Collections of validatable objects are validated item by item. Use `.DisableValidation()` on a route to opt out of automatic validation.

```csharp
app.MapPost("/users/import", (CreateUserRequest[] requests) =>
    TypedResults.Ok(new { Count = requests.Length }));

app.MapPost("/users/unchecked", (CreateUserRequest request) =>
    TypedResults.Ok(request.Name))
    .DisableValidation();
```

Map these routes before `app.Run()`. Collection errors include the parameter name and item index, for example `requests[0].Name`. The validation response contains messages grouped by property; error codes and metadata remain available from direct validation results.

### Translating validation errors

Pass the type identifying your embedded `.resx` resources, or a `ResourceManager`:

```csharp
builder.Services.AddSecureHiveValidation(typeof(ValidationMessages));

// Alternatively, use the generated resource manager:
builder.Services.AddSecureHiveValidation(ValidationMessages.ResourceManager);

// For resources without a generated type:
builder.Services.AddSecureHiveValidation(new System.Resources.ResourceManager(
    "MyApp.Resources.ValidationMessages", typeof(Program).Assembly));
```

Choose one registration. Add resource entries keyed by error code, for example `Validation.Required` in `ValidationMessages.resx` and `ValidationMessages.de.resx`. Translated text can contain the same metadata placeholders as descriptions, such as `{DisplayName}`, `{PropertyName}`, and `{MinimumLength}`. Classified values remain masked.

For example, add these entries to resources embedded in your application:

| Key                     | `ValidationMessages.resx`    | `ValidationMessages.de.resx`      |
|-------------------------|------------------------------|-----------------------------------|
| `Validation.Required`   | `{DisplayName} is required.` | `{DisplayName} ist erforderlich.` |
| `Registration.UserName` | `User name`                  | `Benutzername`                    |

The integration reads `Accept-Language` directly and selects the highest-priority valid culture with a nonzero quality value. Standard resource fallback applies, so `de-CH` can use `ValidationMessages.de.resx`. Missing, malformed, or wildcard-only headers use the neutral resources. Unknown resource keys retain the original error description.

Use `SecureHive.Validation.DisplayNameAttribute` to supply an English display name and a separate resource key:

```csharp
[DisplayName("User name", ResourceKey = "Registration.UserName")]
[Required(
    Code = "Validation.Required",
    Description = "{DisplayName} is required.")]
public string? UserName { get; init; }
```

Add `Registration.UserName` to the same resources, for example `User name` in the neutral file and `Benutzername` in the German file. Only the HTTP response resolves `{DisplayName}` using the request language. The error description stays English for monitoring. Missing display-name resources fall back to the supplied English name. The standard `System.ComponentModel.DisplayNameAttribute` is also supported and always remains literal, even if its text matches a resource key. Omitting `ResourceKey` on `SecureHive.Validation.DisplayName` also keeps the name literal. Response property keys remain the CLR property names. If both namespaces are imported, qualify the attribute or use a `using DisplayName = SecureHive.Validation.DisplayNameAttribute;` alias.

Validation attributes use `Code` as the message resource key. `ResourceKey` belongs only to `SecureHive.Validation.DisplayNameAttribute`. If the message key is missing, the original description template is used. Custom validation also uses its error code for translation: `context.ValidationFailed(nameof(UserName), "Validation.Required", "{DisplayName} is required.")`.

No request localization middleware is needed. This translation only affects SecureHive validation messages in the HTTP response; it does not change `CurrentCulture` or `CurrentUICulture`, exception messages, or errors returned by calling `Validate()` directly.

## Custom validation

Mark one custom validation method with `[ValidationCustomization]`. A synchronous method is called from `Validate()`. An asynchronous method causes the generated type to implement `SecureHive.Validation.IAsyncValidatableObject` and expose `Task<ErrorOr<Success>> ValidateAsync(IServiceProvider, CancellationToken)` instead.

```csharp
using SecureHive.Validation;

[ValidatableObject]
public partial class User
{
    [Required]
    public string? Name { get; set; }

    [ValidationCustomization]
    private void ValidateCustomRules(ValidationContext context)
    {
        if (Name == "blocked")
            context.ValidationFailed(
                nameof(Name),
                "User.Blocked",
                "{DisplayName} cannot use this value."
            );
    }
}
```

Custom validation runs after property rules and nested validation, even if they produced errors. Check for missing or invalid inputs before using them. Synchronous validation creates a context without a service provider.

To add custom placeholders, populate `context.PropertyMetaData[propertyName]` before calling `ValidationFailed`. The generator prepares metadata for properties with validation attributes, display names, nested validation, or a role as a comparison target. For other properties, create the metadata dictionary yourself; without it, `ValidationFailed` supplies only `{PropertyName}`.

Asynchronous custom validation methods can return `ValueTask` or `Task` and accept an optional `CancellationToken`. Use `context.ServiceProvider` to resolve application services. For example, define an application service that checks user name availability:

```csharp
using SecureHive.Validation;
using Microsoft.Extensions.DependencyInjection;

[ValidatableObject]
public partial class RegisterUserRequest
{
    [Required]
    public string? Name { get; init; }

    [ValidationCustomization]
    private async ValueTask ValidateCustomRulesAsync(
        ValidationContext context,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(Name))
            return;

        var directory = context.ServiceProvider!.GetRequiredService<IUserDirectory>();

        if (await directory.IsNameTakenAsync(Name, cancellationToken))
        {
            context.ValidationFailed(
                nameof(Name),
                "User.NameTaken",
                "{DisplayName} is already taken.");
        }
    }
}

public interface IUserDirectory
{
    Task<bool> IsNameTakenAsync(string name, CancellationToken cancellationToken);
}
```

Register your `IUserDirectory` implementation in the application's service collection. In a Minimal API, the integration supplies request services and the request cancellation token automatically. Outside HTTP, call the generated method with your application or scoped service provider:

```csharp
var result = await request.ValidateAsync(serviceProvider, cancellationToken);
```

The generated async validator requires a non-null service provider and implements `IAsyncValidatableObject`; it does not also generate `Validate()`. Dependency resolution failures and exceptions from your rules propagate to the caller rather than becoming validation errors.

## Error descriptions and metadata

Set `Description` on validation attributes to customize the returned error description. Templates can use metadata placeholders such as `{PropertyName}` and `{DisplayName}`. Display names can come from `System.ComponentModel.DisplayNameAttribute` or `SecureHive.Validation.DisplayNameAttribute`; otherwise, the property name is used.

Use `ValidationMetadataKeys` when reading or writing validation metadata, for example `error.Metadata[ValidationMetadataKeys.DisplayName]` or `meta[ValidationMetadataKeys.Minimum]`. The constants match the existing metadata keys and template placeholder names.

```csharp
using SecureHive.Validation;

[ValidatableObject]
public partial class User
{
    [DisplayName("User name")]
    [Required(Description = "The {DisplayName} field is required.")]
    public string? Name { get; set; }
}
```

Common placeholders are listed below. A rule's metadata is available on the property alongside the general metadata.

| Placeholder                          | Source                                                                   |
|--------------------------------------|--------------------------------------------------------------------------|
| `{PropertyName}`                     | CLR property name.                                                       |
| `{DisplayName}`                      | Configured display name, or the property name.                           |
| `{Value}`                            | Property value; classification is applied to its message representation. |
| `{Minimum}`, `{Maximum}`             | Range or bound comparison attributes.                                    |
| `{MinimumLength}`, `{MaximumLength}` | `Length`.                                                                |
| `{Values}`                           | `AllowedValues` or `DeniedValues`, as comma-separated text.              |
| `{Pattern}`                          | `Regex`.                                                                 |
| `{OtherProperty}`                    | Name of the property referenced by `Compare`.                            |

Placeholders are case-sensitive; unmatched placeholders remain in the description. `ValidationMetadataKeys.DescriptionTemplate` retains the unformatted template for response translation. Null metadata values are omitted from the error's metadata dictionary.

For example, inspect the failing property after checking `result.IsError`:

```csharp
foreach (var error in result.Errors)
{
    if (error.Metadata is not null &&
        error.Metadata.TryGetValue(ValidationMetadataKeys.PropertyName, out var propertyName))
    {
        Console.WriteLine($"{propertyName}: {error.Description}");
    }
}
```

## Sensitive values

Use `[DataClassification]` to control how `{Value}` appears in error descriptions and translated HTTP validation messages:

```csharp
[DataClassification("Private")]
[DeniedValues("reserved", Description = "{DisplayName} cannot use '{Value}'.")]
public string? UserName { get; init; }

[DataClassification('*')]
[Length(12, 100, Description = "{DisplayName} value '{Value}' has an invalid length.")]
public string? AccessCode { get; init; }
```

The string overload replaces the value with a label (`Private`); the character overload replaces each character with the supplied character. **Classification masks message text only.** `error.Metadata[ValidationMetadataKeys.Value]` still contains the original value. Avoid logging or serializing the entire metadata dictionary when it can contain sensitive data. Classification does not redact values embedded in literal descriptions or other metadata placeholders.

## Custom validation attributes

Create a custom attribute by deriving from `ValidationAttribute`. The generator discovers derived attributes automatically. Implement `Validate` to report failures and `AddMetaData` to supply template values:

```csharp
using SecureHive.Validation;

public sealed class StartsWithAttribute(string prefix) : ValidationAttribute
{
    public string Prefix { get; } = prefix;

    public override void Validate<TPropertyType>(
        ValidationContext context,
        TPropertyType value,
        string propertyName
    )
    {
        if (value is null)
            return;

        if (value is string text && text.StartsWith(Prefix, StringComparison.Ordinal))
            return;

        context.ValidationFailed(
            propertyName,
            Code ?? "Validation.StartsWith",
            Description ?? "The {DisplayName} field must start with {Prefix}."
        );
    }

    public override void AddMetaData(Dictionary<string, object?> metadata) =>
        metadata["Prefix"] = Prefix;
}
```

Apply it like any built-in rule:

```csharp
[Required]
[StartsWith("ORD-", Code = "Order.InvalidPrefix")]
public string? OrderNumber { get; init; }
```

This example accepts `null` so that `[Required]` controls presence. Generated validators cache attribute instances in static fields. Keep custom attributes stateless during validation and safe for concurrent use; place per-call data in `ValidationContext`.

## Samples and troubleshooting

The [sample application](samples/SecureHive.Validation.Sample) demonstrates synchronous and asynchronous validation, nested objects, custom attributes, localization, collection endpoints, and disabling automatic validation. From a repository checkout with the .NET SDK specified by `global.json`, run:

```bash
dotnet run --project samples/SecureHive.Validation.Sample -- --urls http://localhost:5000
```

It prints standalone validation results and starts a Minimal API. The root endpoint lists the available routes. See the [sample request file](samples/SecureHive.Validation.Sample/SecureHive.Validation.Sample.http) for HTTP examples; set its `@hostAddress` to `http://localhost:5000` for the command above.

Try an invalid request with German validation messages:

```bash
curl -i http://localhost:5000/synchronous/registrations \
  -H 'Content-Type: application/json' \
  -H 'Accept-Language: de-CH' \
  -d '{"userName":"","age":16}'
```

If a generated validation method is missing:

- Check that the type has `[ValidatableObject]`, is `partial`, and uses attributes from `SecureHive.Validation`. Diagnostic `SHVAL001` means the validated type is missing `partial`.
- Build the project so the source generator runs, and check compiler diagnostics.
- If the type or one of its nested validatable properties has async validation, call `ValidateAsync` instead of `Validate`.
- Use one instance method marked `[ValidationCustomization]` with a supported signature: `void Method(ValidationContext)`, or `Task`/`ValueTask Method(ValidationContext, CancellationToken)` with the token optionally omitted. Unsupported signatures are not used by the generator.

If invalid Minimal API requests reach your handler, check that `AddSecureHiveValidation()` is registered, the request type exposes a validation interface, and the endpoint does not use `.DisableValidation()`. For translation problems, check embedded resource names, error-code keys, and `DisplayName.ResourceKey`; direct `Validate()` calls keep their original descriptions.

## Development

### Prerequisites

- [.NET SDK 11](https://dotnet.microsoft.com/download) (the exact version is pinned in `global.json`)
- `make` (optional, for the shortcuts below)

### Getting started

```bash
make restore   # restore local tools and NuGet packages
make build     # build the solution
make test      # run all tests
```

Before you open a pull request, run all checks at once:

```bash
make check     # restore, build, test, lint, license
```

#### Make targets

| Target          | Description                                                  |
|-----------------|--------------------------------------------------------------|
| `make help`     | List all targets                                             |
| `make restore`  | Restore local dotnet tools and NuGet packages                |
| `make build`    | Build the solution                                           |
| `make test`     | Run all tests                                                |
| `make coverage` | Run tests with code coverage and create an HTML report       |
| `make format`   | Apply code formatting                                        |
| `make lint`     | Check code formatting without changing files                 |
| `make license`  | Check the licenses of all NuGet packages                     |
| `make outdated` | List outdated NuGet packages                                 |
| `make version`  | Show the version calculated by GitVersion                    |
| `make clean`    | Remove build output and test results                         |
| `make check`    | Run all pre-PR checks                                        |

Use `CONFIGURATION=Release` to build in release mode, e.g. `make build CONFIGURATION=Release`.

Without `make`, use the `dotnet` CLI directly:

```bash
dotnet tool restore
dotnet build
dotnet test
dotnet format
```

#### Private GitHub Packages

Packages matching `SecureHive.*` are restored from GitHub Packages. CI authenticates
this source automatically. Locally, authenticate once with a personal access token
with the `read:packages` scope:

```bash
dotnet nuget update source GitHub -u <github-user> -p <token> --store-password-in-clear-text
```

On Windows, you can omit `--store-password-in-clear-text`.

### Project structure

```text
.
├── src/                       # Application and library projects (packed as NuGet packages)
├── samples/                   # Sample application
├── tests/                     # Test projects (xUnit v3, Microsoft.Testing.Platform)
├── .github/                   # Workflows, issue and pull request templates
├── Directory.Build.props      # Shared build and package settings
├── Directory.Packages.props   # Central package versions
├── global.json                # Pinned .NET SDK and test runner
├── GitVersion.yml             # Versioning configuration
├── NuGet.config               # Package sources and source mapping
├── renovate.json5             # Dependency update configuration
└── AGENTS.md                  # Instructions for AI coding agents
```

Conventions:

- Put production projects in `src/` and test projects in `tests/`.
- Name test projects `<Project>.Test` and `<Project>.IntegrationTest`. They get access
  to `internal` members of `<Project>` automatically.
- Projects in `tests/` reference xUnit, code coverage, and TRX reporting automatically.
  Do not add these packages again.
- Add package versions only to `Directory.Packages.props`, never to a project file.
- Commit the `packages.lock.json` files. CI restores in locked mode and fails if
  they are out of date.

Example: add a library and its tests

```bash
dotnet new classlib -o src/My.Library
dotnet new console -o tests/My.Library.Test
dotnet sln add src/My.Library tests/My.Library.Test
dotnet add tests/My.Library.Test reference src/My.Library
```

### CI/CD

All workflows use the reusable workflows from
[Neskatin/Workflows](https://github.com/Neskatin/Workflows).

| Workflow                                            | Trigger                                    | What it does                                                         |
|-----------------------------------------------------|--------------------------------------------|----------------------------------------------------------------------|
| [PR Validation](.github/workflows/pr.yml)           | Pull requests to `main`, manual            | Lint, test, build, and pack (no publishing)                          |
| [Nightly](.github/workflows/nightly.yml)            | Daily at 02:00 UTC on `main`, manual       | Lint, test, build, and NuGet Audit (fails on high vulnerabilities)   |
| [Deployment](.github/workflows/deployment.yml)      | Push to `main` with changes in `src/` etc. | Version, pack, publish to GitHub Packages, tag `v<version>` and `latest` |

Publishing and tagging run in the GitHub Environment `SecureHive.Validation`. Add protection
rules there if releases need an approval.

### Versioning

Versions are calculated by [GitVersion](https://gitversion.net) from git history and
`v`-prefixed tags. By default, each release increments the patch version. To bump a
different part, add one of these to a commit message (the
[pull request template](.github/pull_request_template.md) has a block for it):

```text
+semver: major
+semver: minor
+semver: patch
```

Run `make version` to see the version for the current commit.

### Dependency updates

[Renovate](https://docs.renovatebot.com) opens pull requests for NuGet packages, the
.NET SDK in `global.json`, and the tools in `dotnet-tools.json` once a month. Minor
and patch NuGet updates are grouped, major updates get their own pull request.
Security updates ignore the schedule. Nothing is merged automatically.

### License compliance

`make license` checks all direct and transitive packages against the allowed licenses
in `nuget-allowed-types.json`. Run it whenever you add or update a package. Use the
other `nuget-*.json` files to ignore packages or to fix packages with missing or
wrong license information.

### AI coding agents

`AGENTS.md` contains the rules for coding, testing, architecture, and pull requests.
`CLAUDE.md` and `GEMINI.md` reference it, so all agents follow the same rules.
Update `AGENTS.md` when your project's conventions change.

### Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Record notable changes in
[CHANGELOG.md](CHANGELOG.md).

## License

This project is licensed under the [MIT License](LICENSE).
