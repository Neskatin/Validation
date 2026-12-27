using System.Text.Json.Serialization;

namespace SecureHive.Validation.Sample.AotApp;

// Native AOT needs source-generated JSON metadata for every request and response type.
[JsonSerializable(typeof(RegistrationRequest))]
internal sealed partial class AotJsonContext : JsonSerializerContext;
