using SecureHive.ErrorOr;

namespace SecureHive.Validation;

/// <summary>
/// Provides helpers for custom validation.
/// </summary>
public sealed class ValidationContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationContext"/> class.
    /// </summary>
    /// <param name="serviceProvider">The service provider available to custom validation.</param>
    public ValidationContext(IServiceProvider? serviceProvider = null)
    {
        ServiceProvider = serviceProvider;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationContext"/> class with an existing error collection.
    /// </summary>
    /// <param name="errors">The collection to which validation errors are added.</param>
    /// <param name="serviceProvider">The service provider available to custom validation.</param>
    public ValidationContext(List<Error> errors, IServiceProvider? serviceProvider = null)
    {
        Errors = errors;
        ServiceProvider = serviceProvider;
    }

    /// <summary>
    /// Gets the validation errors collected by this context.
    /// </summary>
    public List<Error> Errors { get; } = [];

    /// <summary>
    /// Gets the service provider available to custom validation.
    /// </summary>
    public IServiceProvider? ServiceProvider { get; }

    /// <summary>
    /// Gets metadata for each property, keyed by property name.
    /// </summary>
    public Dictionary<string, Dictionary<string, object?>> PropertyMetaData { get; } = new();

    /// <summary>
    /// Adds a validation error, formatting description placeholders with the property's metadata.
    /// </summary>
    /// <param name="propertyName">The name of the property that failed validation.</param>
    /// <param name="code">The validation error code.</param>
    /// <param name="description">The error description, optionally containing metadata placeholders.</param>
    public void ValidationFailed(string propertyName, string code, string description)
    {
        var metadata = PropertyMetaData.GetValueOrDefault(propertyName) ?? new Dictionary<string, object?>
        {
            [ValidationMetadataKeys.PropertyName] = propertyName
        };
        var formattedDescription = FormatDescription(description, metadata);
        var errorMetadata = ToErrorMetadata(metadata);
        errorMetadata[ValidationMetadataKeys.DescriptionTemplate] = description;

        Errors.Add(Error.Validation(code, formattedDescription, errorMetadata));
    }

    /// <summary>
    /// Creates a validation result from the errors collected by this context.
    /// </summary>
    /// <returns>A successful result if no errors were collected; otherwise, the collected errors.</returns>
    public ErrorOr<Success> ToResult()
    {
        return Errors.Count == 0
            ? Result.Success
            : Errors;
    }

    private static string FormatDescription(string description, Dictionary<string, object?> metadata)
    {
        var formattedDescription = description;

        foreach (var item in metadata)
        {
            var value = item.Key == ValidationMetadataKeys.Value
                ? GetDescriptionValue(item.Value, metadata.GetValueOrDefault(ValidationMetadataKeys.DataClassification))
                : item.Value;

            formattedDescription = formattedDescription.Replace(
                $"{{{item.Key}}}",
                Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)
            );
        }

        return formattedDescription;
    }

    private static object? GetDescriptionValue(object? value, object? dataClassification)
    {
        if (dataClassification is string classification)
            return classification;

        if (dataClassification is char replacementCharacter)
        {
            var valueText = Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
            return new string(replacementCharacter, valueText?.Length ?? 0);
        }

        return value;
    }

    private static Dictionary<string, object> ToErrorMetadata(Dictionary<string, object?> metadata)
    {
        var errorMetadata = new Dictionary<string, object>();

        foreach (var item in metadata)
        {
            if (item.Value is not null)
                errorMetadata[item.Key] = item.Value;
        }

        return errorMetadata;
    }
}
