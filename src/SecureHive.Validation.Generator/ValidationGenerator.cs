using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace SecureHive.Validation.Generator;

/// <summary>
/// Generates validation implementations for types marked with
/// <c>SecureHive.Validation.ValidatableObjectAttribute</c>.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed partial class ValidationGenerator : IIncrementalGenerator
{
    private const string ValidatableObjectAttributeName = "SecureHive.Validation.ValidatableObjectAttribute";
    private const string ValidationCustomizationAttributeName = "SecureHive.Validation.ValidationCustomizationAttribute";
    private const string ValidationAttributeName = "SecureHive.Validation.ValidationAttribute";
    private const string ValidationContextName = "SecureHive.Validation.ValidationContext";
    private const string DataClassificationAttributeName = "SecureHive.Validation.DataClassificationAttribute";
    private const string ValidatableObjectName = "SecureHive.Validation.IValidatableObject";
    private const string AsyncValidatableObjectName = "SecureHive.Validation.IAsyncValidatableObject";
    private const string CancellationTokenName = "System.Threading.CancellationToken";
    private const string TaskName = "System.Threading.Tasks.Task";
    private const string ValueTaskName = "System.Threading.Tasks.ValueTask";
    private const string DisplayNameAttributeName = "System.ComponentModel.DisplayNameAttribute";
    private const string CustomDisplayNameAttributeName = "SecureHive.Validation.DisplayNameAttribute";
    private const string CompareAttributeName = "SecureHive.Validation.CompareAttribute";
    private const string RegexAttributeName = "SecureHive.Validation.RegexAttribute";
    private const string InEnumAttributeName = "SecureHive.Validation.InEnumAttribute";

    private static readonly DiagnosticDescriptor _typeMustBePartial = new(
        "SHVAL001",
        "Validated type must be partial",
        "Type '{0}' must be partial for SecureHive validation generation",
        "SecureHive.Validation",
        DiagnosticSeverity.Error,
        true
    );

    /// <summary>
    /// Registers the incremental validation source-generation pipeline.
    /// </summary>
    /// <param name="context">The initialization context used to register generator operations.</param>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var validationTypes = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                ValidatableObjectAttributeName,
                static (node, _) => node is TypeDeclarationSyntax,
                static (context, cancellationToken) =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    return CreateValidationType(context);
                }
            )
            .Where(static validationType => validationType is not null);

        context.RegisterSourceOutput(validationTypes, static (context, validationType) =>
        {
            if (validationType is null)
                return;

            if (!validationType.IsPartial)
            {
                context.ReportDiagnostic(Diagnostic.Create(_typeMustBePartial, validationType.Location, validationType.Name));

                return;
            }

            context.AddSource(
                $"{validationType.HintName}.SecureHiveValidation.g.cs",
                SourceText.From(GenerateSource(validationType), Encoding.UTF8)
            );
        });
    }
}
