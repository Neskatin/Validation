using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace SecureHive.Validation.Generator;

public sealed partial class ValidationGenerator
{
    private static ValidationType? CreateValidationType(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetNode is not TypeDeclarationSyntax syntax)
            return null;

        var type = (INamedTypeSymbol)context.TargetSymbol;

        var candidateProperties = type
            .GetMembers()
            .OfType<IPropertySymbol>()
            .Where(static property => !property.IsStatic && property.GetMethod is not null && property.Parameters.Length == 0)
            .Select(CreateValidationProperty)
            .ToImmutableArray();
        var comparisonTargets = new HashSet<string>(candidateProperties
            .SelectMany(static property => property.Attributes)
            .Where(static attribute => attribute.ComparisonExpression is not null)
            .Select(static attribute => attribute.ComparisonExpression!));
        var properties = candidateProperties
            .Where(property => property.Attributes.Length > 0 ||
                               property.DisplayName is not null ||
                               property.NestedValidation != NestedValidationKind.None ||
                               comparisonTargets.Contains(property.Name))
            .ToImmutableArray();

        return new(
            type.Name,
            type.ContainingNamespace.IsGlobalNamespace ? null : type.ContainingNamespace.ToDisplayString(),
            GetContainingTypes(type),
            GetTypeKeyword(type),
            IsPartial(syntax),
            GetCustomizationMethod(type),
            properties,
            type.Locations.FirstOrDefault(),
            ToHintName(type)
        );
    }

    private static CustomizationMethod? GetCustomizationMethod(INamedTypeSymbol type) =>
        type
            .GetMembers()
            .OfType<IMethodSymbol>()
            .Where(static method => !method.IsStatic && method.GetAttributes().Any(static attribute =>
                attribute.AttributeClass?.ToDisplayString() == ValidationCustomizationAttributeName
            ))
            .Select(ToCustomizationMethod)
            .FirstOrDefault(static method => method is not null);

    private static CustomizationMethod? ToCustomizationMethod(IMethodSymbol method)
    {
        if (method.ReturnsVoid)
        {
            if (method.Parameters.Length == 1 && IsType(method.Parameters[0].Type, ValidationContextName))
                return new(method.Name, false, false);

            return null;
        }

        if (!IsType(method.ReturnType, TaskName) && !IsType(method.ReturnType, ValueTaskName))
            return null;

        if (method.Parameters.Length == 1 && IsType(method.Parameters[0].Type, ValidationContextName))
            return new(method.Name, true, false);

        if (method.Parameters.Length == 2 &&
            IsType(method.Parameters[0].Type, ValidationContextName) &&
            IsType(method.Parameters[1].Type, CancellationTokenName))
        {
            return new(method.Name, true, true);
        }

        return null;
    }

    private static bool IsType(ITypeSymbol type, string metadataName) =>
        type.ToDisplayString() == metadataName;

    private static ValidationProperty CreateValidationProperty(IPropertySymbol property)
    {
        var attributeData = property
            .GetAttributes()
            .Where(static attribute => InheritsFrom(attribute.AttributeClass, ValidationAttributeName))
            .ToImmutableArray();
        var attributes = ImmutableArray.CreateBuilder<ValidationAttributeSource>(attributeData.Length);
        var displayName = GetDisplayNameSource(property);

        for (var i = 0; i < attributeData.Length; i++)
        {
            var creation = ToAttributeCreation(attributeData[i], property);

            if (creation is null)
                continue;

            var variableName = $"__{property.Name}ValidationAttribute{i}";

            attributes.Add(new(
                variableName,
                creation,
                ToComparisonExpression(attributeData[i], property)
            ));
        }

        return new(
            property.Name,
            displayName,
            GetDataClassification(property),
            attributes.ToImmutable(),
            GetNestedValidationKind(property.Type),
            CanBeNull(property.Type)
        );
    }

    private static string? ToComparisonExpression(AttributeData attribute, IPropertySymbol property)
    {
        if (attribute.AttributeClass?.ToDisplayString() != CompareAttributeName)
            return null;

        var otherProperty = GetConstructorStringValue(attribute, 0);

        if (string.IsNullOrWhiteSpace(otherProperty))
            return null;

        var otherPropertySymbol = property.ContainingType
            .GetMembers(otherProperty!)
            .OfType<IPropertySymbol>()
            .FirstOrDefault(static candidate =>
                !candidate.IsStatic &&
                candidate.GetMethod is not null &&
                candidate.Parameters.Length == 0
            );

        return otherPropertySymbol is null ? null : otherProperty;
    }

    private static NestedValidationKind GetNestedValidationKind(ITypeSymbol type)
    {
        if (RequiresAsyncValidation(type, new()))
            return NestedValidationKind.Async;

        if (RequiresSyncValidation(type))
            return NestedValidationKind.Sync;

        return NestedValidationKind.None;
    }

    private static bool RequiresAsyncValidation(ITypeSymbol type, HashSet<string> visitedTypes)
    {
        if (ImplementsInterface(type, AsyncValidatableObjectName))
            return true;

        if (type is not INamedTypeSymbol namedType ||
            !HasValidatableObjectAttribute(namedType) ||
            !visitedTypes.Add(namedType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)))
        {
            return false;
        }

        if (GetCustomizationMethod(namedType) is { IsAsync: true })
            return true;

        foreach (var property in namedType
            .GetMembers()
            .OfType<IPropertySymbol>()
            .Where(static property => !property.IsStatic && property.GetMethod is not null && property.Parameters.Length == 0))
        {
            if (RequiresAsyncValidation(property.Type, visitedTypes))
                return true;
        }

        return false;
    }

    private static bool RequiresSyncValidation(ITypeSymbol type) =>
        ImplementsInterface(type, ValidatableObjectName) ||
        (type is INamedTypeSymbol namedType && HasValidatableObjectAttribute(namedType));

    private static bool ImplementsInterface(ITypeSymbol type, string metadataName) =>
        type.AllInterfaces.Any(@interface => @interface.ToDisplayString() == metadataName);

    private static bool HasValidatableObjectAttribute(INamedTypeSymbol type) =>
        type.GetAttributes().Any(static attribute =>
            attribute.AttributeClass?.ToDisplayString() == ValidatableObjectAttributeName
        );

    private static bool CanBeNull(ITypeSymbol type) =>
        type.IsReferenceType || type.NullableAnnotation == NullableAnnotation.Annotated;

    private static bool IsPartial(TypeDeclarationSyntax syntax) =>
        syntax.Modifiers.Any(SyntaxKind.PartialKeyword);

    private static string GetTypeKeyword(INamedTypeSymbol type) =>
        type.TypeKind == TypeKind.Struct
            ? type.IsRecord ? "record struct" : "struct"
            : type.IsRecord ? "record" : "class";

    private static ImmutableArray<ContainingType> GetContainingTypes(INamedTypeSymbol type)
    {
        var containingTypes = ImmutableArray.CreateBuilder<ContainingType>();

        for (var containingType = type.ContainingType; containingType is not null; containingType = containingType.ContainingType)
            containingTypes.Add(new(containingType.Name, GetTypeKeyword(containingType)));

        containingTypes.Reverse();

        return containingTypes.ToImmutable();
    }

    private static string ToHintName(INamedTypeSymbol type) =>
        type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            .Replace("global::", string.Empty)
            .Replace('<', '_')
            .Replace('>', '_')
            .Replace('.', '_');
}
