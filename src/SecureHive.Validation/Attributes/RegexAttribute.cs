using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace SecureHive.Validation;

/// <summary>
/// Validates that a string matches a regular expression.
/// </summary>
public sealed class RegexAttribute : ValidationAttribute
{
    private readonly Regex _regex;

    /// <summary>
    /// Initializes a new instance of the <see cref="RegexAttribute"/> class from a regular expression pattern.
    /// </summary>
    /// <param name="pattern">The regular expression pattern.</param>
    public RegexAttribute([StringSyntax("Regex")] string pattern)
        : this(new Regex(pattern))
    {
        Pattern = pattern;
    }

    /// <summary>
    /// Marks this attribute for source-generator construction from a regex factory method.
    /// </summary>
    /// <param name="regexFactoryType">The type that declares the regex factory method.</param>
    /// <param name="regexFactoryMethod">The name of a static parameterless regex factory method.</param>
    public RegexAttribute(Type regexFactoryType, string regexFactoryMethod)
    {
        ArgumentNullException.ThrowIfNull(regexFactoryType);
        ArgumentException.ThrowIfNullOrWhiteSpace(regexFactoryMethod);

        throw new NotSupportedException(
            "This constructor is only supported by the SecureHive.Validation source generator. Use RegexAttribute(Regex) for runtime construction."
        );
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RegexAttribute"/> class from an existing regular expression.
    /// </summary>
    /// <param name="regex">The regular expression.</param>
    public RegexAttribute(Regex regex)
    {
        ArgumentNullException.ThrowIfNull(regex);

        _regex = regex;
        Pattern = regex.ToString();
    }

    /// <summary>
    /// Gets the regular expression pattern.
    /// </summary>
    public string Pattern { get; }

    /// <inheritdoc />
    public override void Validate<TPropertyType>(ValidationContext context, TPropertyType value, string propertyName)
    {
        if (value is null)
            return;

        if (value is string stringValue && _regex.IsMatch(stringValue))
            return;

        context.ValidationFailed(
            propertyName,
            Code ?? "Validation.Regex",
            Description ?? "The {DisplayName} field is not in the correct format."
        );
    }

    /// <inheritdoc />
    public override void AddMetaData(Dictionary<string, object?> meta) => meta[ValidationMetadataKeys.Pattern] = Pattern;
}
