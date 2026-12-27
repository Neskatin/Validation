# SecureHive.Validation

[![PR Validation](https://github.com/Neskatin/Validation/actions/workflows/pr.yml/badge.svg)](https://github.com/Neskatin/Validation/actions/workflows/pr.yml)
[![Deployment](https://github.com/Neskatin/Validation/actions/workflows/deployment.yml/badge.svg)](https://github.com/Neskatin/Validation/actions/workflows/deployment.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](https://github.com/Neskatin/Validation/blob/main/LICENSE)

Source-generated object validation for .NET. Put attributes on your model, call the generated `Validate()` method, and get all failures back as [`SecureHive.ErrorOr`](https://github.com/Neskatin/ErrorOr) errors.

- Validation code is generated at compile time; no service registration is needed.
- Nested objects, custom rules, and async rules with dependency injection are supported.
- Compatible with Native AOT and trimming.
- Optional ASP.NET Core package: automatic Minimal API validation with translated error messages.

| Package                            | Use it for                                                        |
|------------------------------------|-------------------------------------------------------------------|
| `SecureHive.Validation`            | Validating objects in any .NET project. Includes the generator.   |
| `SecureHive.Validation.AspNetCore` | Validating Minimal API requests. Includes the core package.       |

## Installation

Then install the package you need:

```bash
dotnet add package SecureHive.Validation
# or, for Minimal APIs
dotnet add package SecureHive.Validation.AspNetCore
```

## Quick start

Mark a `partial` type with `[ValidatableObject]` and add rules to its properties:

```csharp
using SecureHive.Validation;

var user = new User { Name = "", Age = 16 };
var result = user.Validate();

if (result.IsError)
{
    foreach (var error in result.Errors)
        Console.WriteLine($"{error.Code}: {error.Description}");
}

[ValidatableObject]
public partial class User
{
    [Required]
    public string? Name { get; init; }

    [Range(18, 120)]
    public int Age { get; init; }
}
```

```text
Validation.Required: The Name field is required.
Validation.Range: The Age field must be between 18 and 120.
```

`Validate()` returns `ErrorOr<Success>` and collects every failure instead of stopping at the first one.

Types enclosing a validated type must be `partial` too. Rules on inherited properties are included.

> The attributes live in `SecureHive.Validation`, not in `System.ComponentModel.DataAnnotations`. Some names exist in both namespaces, so avoid importing both in the same file.

## Built-in rules

| Attribute                                              | The value must                                                          |
|--------------------------------------------------------|-------------------------------------------------------------------------|
| `[Required]`                                           | Not be `null`, blank, an empty collection, or the type's default value. |
| `[Length(3, 100)]`                                     | Have a string length or item count within the bounds, inclusive.        |
| `[Range(18, 120)]`                                     | Be within the bounds, inclusive.                                        |
| `[GreaterThan(0)]`, `[GreaterThanOrEqualTo(0)]`        | Be above, or at least, the minimum.                                     |
| `[LessThan(100)]`, `[LessThanOrEqualTo(100)]`          | Be below, or at most, the maximum.                                      |
| `[AllowedValues("reader", "editor")]`                  | Be one of the listed values.                                            |
| `[DeniedValues("admin", "root")]`                      | Not be one of the listed values.                                        |
| `[Compare(nameof(Password))]`                          | Equal another property.                                                 |
| `[Compare(nameof(StartsAt), CompareType.Greater)]`     | Compare to another property as specified.                               |
| `[Regex("^[A-Z]{2}$")]`                                | Match the pattern.                                                      |
| `[Base64String]`                                       | Be valid Base64.                                                        |
| `[IsInEnum]`                                           | Be a defined enum value or a valid `[Flags]` combination.               |

Things to know:

- **`null` values:** Length, range, bound, regex, Base64, and enum rules accept `null`. Add `[Required]` when a value must be present.
- **Default values:** `[Required]` rejects `0` and `false`. Use `[Required(AllowDefault = true)]` to accept them, or `AllowEmptyStrings = true` to accept blank strings.
- **Numeric types:** Bounds must have the same type as the property, for example `[Range(0L, 100L)]` for a `long`.

To use a `[GeneratedRegex]`, pass its declaring type and method name:

```csharp
[ValidatableObject]
public partial class Product
{
    [Regex(typeof(Product), nameof(CodeRegex))]
    public string? Code { get; init; }

    [GeneratedRegex("^[A-Z]{2}-[0-9]{4}$")]
    private static partial Regex CodeRegex();
}
```

## Error codes and messages

Every rule accepts a `Code` and a `Description`. The default code is `Validation.` plus the attribute name, for example `Validation.Required`.

```csharp
[DisplayName("User name")]
[Length(3, 20,
    Code = "User.NameLength",
    Description = "{DisplayName} must have {MinimumLength} to {MaximumLength} characters.")]
public string? Name { get; init; }
```

| Placeholder                          | Available for                                                   |
|--------------------------------------|-----------------------------------------------------------------|
| `{PropertyName}`, `{DisplayName}`    | All rules. The display name falls back to the property name.    |
| `{Value}`                            | All rules.                                                      |
| `{Minimum}`, `{Maximum}`             | `Range` and the greater/less than rules                         |
| `{MinimumLength}`, `{MaximumLength}` | `Length`                                                        |
| `{Values}`                           | `AllowedValues`, `DeniedValues`                                 |
| `{OtherProperty}`                    | `Compare`                                                       |
| `{Pattern}`                          | `Regex`                                                         |

The same values are available in `error.Metadata`, using the keys in `ValidationMetadataKeys`.

### Sensitive values

`[DataClassification]` hides the property value in messages that use `{Value}`:

```csharp
[DataClassification("Private")] // shows "Private"
public string? Email { get; init; }

[DataClassification('*')]       // shows one * per character
public string? AccessCode { get; init; }
```

**This masks messages only.** `error.Metadata` still contains the original value, so do not log or serialize it for sensitive properties.

## Nested objects

Properties whose type is also a `[ValidatableObject]` are validated automatically:

```csharp
[ValidatableObject]
public partial class Order
{
    [Required]
    public Address? Address { get; init; }
}

[ValidatableObject]
public partial class Address
{
    [Required]
    public string? City { get; init; }
}
```

- A `null` nested object is skipped unless it is `[Required]`.
- Nested errors keep their own property name: `City`, not `Address.City`.
- Items of collection properties are not validated. Use a custom rule for them.

## Custom rules

### On a type

Mark one method with `[ValidationCustomization]`. It runs after all other rules, even if they failed:

```csharp
[ValidatableObject]
public partial class Booking
{
    public int Guests { get; init; }
    public int Beds { get; init; }

    [ValidationCustomization]
    private void ValidateBeds(ValidationContext context)
    {
        if (Guests > Beds)
            context.ValidationFailed(nameof(Beds), "Booking.TooFewBeds", "There are not enough beds.");
    }
}
```

### Asynchronous rules

Return `Task` or `ValueTask` to run async code and resolve services. The `CancellationToken` parameter is optional:

```csharp
[ValidatableObject]
public partial class Registration
{
    [Required]
    public string? Name { get; init; }

    [ValidationCustomization]
    private async ValueTask ValidateNameAsync(ValidationContext context, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(Name))
            return;

        // IUserDirectory is a service of your application.
        var directory = context.ServiceProvider!.GetRequiredService<IUserDirectory>();

        if (await directory.IsNameTakenAsync(Name, cancellationToken))
            context.ValidationFailed(nameof(Name), "User.NameTaken", "{DisplayName} is already taken.");
    }
}
```

The type then has `ValidateAsync` **instead of** `Validate`. The same applies to every type that contains it as a nested object:

```csharp
var result = await registration.ValidateAsync(serviceProvider, cancellationToken);
```

### As a reusable attribute

Derive from `ValidationAttribute`:

```csharp
public sealed class StartsWithAttribute(string prefix) : ValidationAttribute
{
    public override void Validate<TPropertyType>(ValidationContext context, TPropertyType value, string propertyName)
    {
        if (value is null || value is string text && text.StartsWith(prefix, StringComparison.Ordinal))
            return;

        context.ValidationFailed(
            propertyName,
            Code ?? "Validation.StartsWith",
            Description ?? "The {DisplayName} field must start with {Prefix}.");
    }

    public override void AddMetaData(Dictionary<string, object?> meta) => meta["Prefix"] = prefix;
}
```

Attribute instances are cached and shared between calls, so keep them stateless.

## Minimal APIs

With `SecureHive.Validation.AspNetCore`, register validation once. Endpoint parameters are then validated before the handler runs:

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSecureHiveValidation();

var app = builder.Build();

app.MapPost("/users", (User user) => TypedResults.Ok(user));

app.Run();
```

Invalid requests get a `400` response:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Name": ["The Name field is required."]
  }
}
```

- Async rules receive the request's services and cancellation token.
- Collection parameters such as `User[] users` are validated item by item, with keys like `users[0].Name`.
- Call `.DisableValidation()` on an endpoint to turn validation off.

### Translated messages

Pass a `.resx` resource type, or a `ResourceManager`, to translate messages based on the `Accept-Language` header:

```csharp
builder.Services.AddSecureHiveValidation(typeof(ValidationMessages));
```

Use the error code as the resource key. Display names are translated when they have a `ResourceKey`:

```csharp
[DisplayName("User name", ResourceKey = "Registration.UserName")]
[Required]
public string? UserName { get; init; }
```

| Key                     | `ValidationMessages.resx`    | `ValidationMessages.de.resx`      |
|-------------------------|------------------------------|-----------------------------------|
| `Validation.Required`   | `{DisplayName} is required.` | `{DisplayName} ist erforderlich.` |
| `Registration.UserName` | `User name`                  | `Benutzername`                    |

Missing keys fall back to the original text. Only the HTTP response is translated; calling `Validate()` directly always returns the original descriptions. Request localization middleware is not needed.

## Native AOT

Both packages work in apps published with `PublishAot`. `Validate()` and `ValidateAsync()` need no extra setup.

For Minimal APIs, use source-generated JSON for your request types and register problem details, which provides the JSON metadata for the `400` response:

```csharp
var builder = WebApplication.CreateSlimBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonContext.Default));
builder.Services.AddProblemDetails();
builder.Services.AddSecureHiveValidation();

[JsonSerializable(typeof(User))]
internal partial class AppJsonContext : JsonSerializerContext;
```

See the [Native AOT sample](https://github.com/Neskatin/Validation/tree/main/samples/SecureHive.Validation.Sample.AotApp) for a complete app.

## Troubleshooting

| Problem                                | Check                                                                                                       |
|----------------------------------------|-------------------------------------------------------------------------------------------------------------|
| Error `SHVAL001`                       | The validated type is not `partial`.                                                                        |
| `Validate()` does not exist            | The type or a nested object has async rules: call `ValidateAsync`. Otherwise, check `[ValidatableObject]`.  |
| Custom method is never called          | It must be a non-static `void`, `Task`, or `ValueTask` method taking a `ValidationContext`.                 |
| Invalid requests reach the handler     | `AddSecureHiveValidation()` is missing, or the endpoint uses `.DisableValidation()`.                        |
| AOT app returns `500` instead of `400` | `AddProblemDetails()` is missing. See [Native AOT](#native-aot).                                            |

## Sample

The [sample project](https://github.com/Neskatin/Validation/tree/main/samples/SecureHive.Validation.Sample) covers all of the above, including translations:

```bash
dotnet run --project samples/SecureHive.Validation.Sample -- --urls http://localhost:5000
```

```bash
curl -i http://localhost:5000/synchronous/registrations \
  -H 'Content-Type: application/json' \
  -H 'Accept-Language: de' \
  -d '{"userName":"","age":16}'
```

## Development

You need the .NET SDK version from `global.json` and the package source from [Installation](#installation), because `SecureHive.ErrorOr` is restored from there.

```bash
make test    # run all tests
make aot     # publish and run the Native AOT sample (needs clang or gcc)
make check   # run everything required before a pull request
make help    # list all other commands
```

## License

[MIT](https://github.com/Neskatin/Validation/blob/main/LICENSE)

## Changelog

See [CHANGELOG.md](https://github.com/Neskatin/Validation/blob/main/CHANGELOG.md) for the changes in each release.
