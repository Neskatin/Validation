using System.Net;
using System.Text;
using SecureHive.Validation.Sample.AotApp;
using SecureHive.Validation.Sample.AotApp.Resources;

// Publish this sample with Native AOT and run it (`make aot`). It sends requests to itself and exits with a non-zero
// code if a check fails.
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));

var builder = WebApplication.CreateSlimBuilder(args);

builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AotJsonContext.Default)
);

// Provides the JSON metadata for the 400 validation response.
builder.Services.AddProblemDetails();
builder.Services.AddSecureHiveValidation(typeof(ValidationMessages));

await using var app = builder.Build();

app.MapPost("/registrations", (RegistrationRequest request) => TypedResults.Ok(request));

await app.StartAsync(timeout.Token);

using var client = new HttpClient { BaseAddress = new(app.Urls.First()) };

var valid = await PostAsync("""{"userName":"alice","email":"alice@example.com","age":30,"permissions":3}""", "en");
var invalid = await PostAsync("""{"userName":"al","email":"invalid","age":5,"permissions":64}""", "en");
var translated = await PostAsync("""{"userName":"al","age":30}""", "de");

await app.StopAsync(timeout.Token);

(string Name, bool Passed)[] checks =
[
    ("valid request with combined flags", valid.Status is HttpStatusCode.OK),
    ("invalid request", invalid.Status is HttpStatusCode.BadRequest),
    ("length error", invalid.Body.Contains("User name must be between 3 and 20 characters.", StringComparison.Ordinal)),
    ("regex error", invalid.Body.Contains("\"Email\"", StringComparison.Ordinal)),
    ("range error", invalid.Body.Contains("Age must be between 18 and 130.", StringComparison.Ordinal)),
    ("undefined flags error", invalid.Body.Contains("\"Permissions\"", StringComparison.Ordinal)),
    ("translated error", translated.Body.Contains("Benutzername muss zwischen 3 und 20 Zeichen lang sein.", StringComparison.Ordinal)),
];

foreach (var (name, passed) in checks)
    Console.WriteLine($"{(passed ? "PASS" : "FAIL")} {name}");

return checks.All(check => check.Passed) ? 0 : 1;

async Task<(HttpStatusCode Status, string Body)> PostAsync(string json, string language)
{
    using var request = new HttpRequestMessage(HttpMethod.Post, "/registrations");
    request.Content = new StringContent(json, Encoding.UTF8, "application/json");
    request.Headers.AcceptLanguage.ParseAdd(language);

    using var response = await client.SendAsync(request, timeout.Token);

    return (response.StatusCode, await response.Content.ReadAsStringAsync(timeout.Token));
}
