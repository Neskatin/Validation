using SecureHive.Validation.Sample.Cases.AspNetCore.Asynchronous;
using SecureHive.Validation.Sample.Cases.AspNetCore.Collections;
using SecureHive.Validation.Sample.Cases.AspNetCore.Synchronous;
using SecureHive.Validation.Sample.Cases.AspNetCore.ValidationDisabled;
using SecureHive.Validation.Sample.Resources;

namespace SecureHive.Validation.Sample;

internal static class Program
{
    private static async Task Main(string[] args)
    {
        SynchronousValidationSample.Run();
        NonNullableNestedObjectSample.Run();

        await AsynchronousValidationSample.RunAsync();
        await NestedAsynchronousValidationSample.RunAsync();

        var builder = WebApplication.CreateBuilder(args);

        // Translate error codes using Accept-Language without changing the application's culture.
        builder.Services.AddSecureHiveValidation(typeof(ValidationMessages));
        // Alternatively: builder.Services.AddSecureHiveValidation(new System.Resources.ResourceManager(typeof(ValidationMessages)));
        builder.Services.AddAsynchronousValidationCase();

        var app = builder.Build();

        app.MapGet("/", () => TypedResults.Ok(new
        {
            Cases = new[]
            {
                "POST /synchronous/registrations",
                "POST /asynchronous/registrations",
                "POST /collections/registrations",
                "POST /validation-disabled/registrations"
            }
        }));

        app.MapSynchronousValidationCase();
        app.MapAsynchronousValidationCase();
        app.MapCollectionValidationCase();
        app.MapValidationDisabledCase();

        await app.RunAsync();
    }
}
