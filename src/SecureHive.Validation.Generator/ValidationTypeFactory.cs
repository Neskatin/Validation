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

        var compilation = context.SemanticModel.Compilation;
        var readableProperties = GetReadableProperties(type, compilation);
        var candidateProperties = readableProperties
            .Select(property => CreateValidationProperty(property, readableProperties, compilation))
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

    /// <summary>
    /// Gets the readable instance properties of a type, base types first, without hidden or overridden members.
    /// </summary>
    private static ImmutableArray<IPropertySymbol> GetReadableProperties(INamedTypeSymbol type, Compilation compilation)
    {
        var properties = new List<IPropertySymbol>();
        var visitedNames = new HashSet<string>();

        for (var current = type; current is not null; current = current.BaseType)
        {
            var accessibleMembers = current
                .GetMembers()
                .Where(member => compilation.IsSymbolAccessibleWithin(member, type, type))
                .ToImmutableArray();

            properties.InsertRange(0, accessibleMembers
                .OfType<IPropertySymbol>()
                .Where(property =>
                    !visitedNames.Contains(property.Name) &&
                    !property.IsStatic &&
                    property.Parameters.Length == 0 &&
                    property.GetMethod is not null &&
                    compilation.IsSymbolAccessibleWithin(property.GetMethod, type, type)
                ));

            // An override that only declares a setter still exposes the inherited getter.
            visitedNames.UnionWith(accessibleMembers
                .Where(static member => member is not IPropertySymbol { IsOverride: true, GetMethod: null })
                .Select(static member => member.Name));
        }

        return properties.ToImmutableArray();
    }

    /// <summary>
    /// Gets the attributes of a property, including those of overridden properties that are not redeclared.
    /// </summary>
    private static ImmutableArray<AttributeData> GetEffectiveAttributes(IPropertySymbol property)
    {
        var attributes = property.GetAttributes();

        for (var overridden = property.OverriddenProperty; overridden is not null; overridden = overridden.OverriddenProperty)
        {
            var declaredAttributes = attributes;
            attributes = attributes.AddRange(overridden.GetAttributes().Where(inherited =>
                !declaredAttributes.Any(declared =>
                    SymbolEqualityComparer.Default.Equals(declared.AttributeClass, inherited.AttributeClass)
                )
            ));
        }

        return attributes;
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

    private static ValidationProperty CreateValidationProperty(
        IPropertySymbol property,
        ImmutableArray<IPropertySymbol> readableProperties,
        Compilation compilation
    )
    {
        var effectiveAttributes = GetEffectiveAttributes(property);
        var attributeData = effectiveAttributes
            .Where(static attribute => InheritsFrom(attribute.AttributeClass, ValidationAttributeName))
            .ToImmutableArray();
        var attributes = ImmutableArray.CreateBuilder<ValidationAttributeSource>(attributeData.Length);
        var displayName = GetDisplayNameSource(effectiveAttributes);

        for (var i = 0; i < attributeData.Length; i++)
        {
            var creation = ToAttributeCreation(attributeData[i], property);

            if (creation is null)
                continue;

            var variableName = $"__{property.Name}ValidationAttribute{i}";

            attributes.Add(new(
                variableName,
                creation,
                ToComparisonExpression(attributeData[i], readableProperties)
            ));
        }

        return new(
            property.Name,
            displayName,
            GetDataClassification(effectiveAttributes),
            attributes.ToImmutable(),
            GetNestedValidationKind(property.Type, compilation),
            CanBeNull(property.Type),
            IsNullableValueType(property.Type)
        );
    }

    private static string? ToComparisonExpression(
        AttributeData attribute,
        ImmutableArray<IPropertySymbol> readableProperties
    )
    {
        if (attribute.AttributeClass?.ToDisplayString() != CompareAttributeName)
            return null;

        var otherProperty = GetConstructorStringValue(attribute, 0);

        if (string.IsNullOrWhiteSpace(otherProperty))
            return null;

        return readableProperties.Any(candidate => candidate.Name == otherProperty) ? otherProperty : null;
    }

    private static NestedValidationKind GetNestedValidationKind(ITypeSymbol type, Compilation compilation)
    {
        type = UnwrapNullable(type);

        if (RequiresAsyncValidation(type, compilation, new()))
            return NestedValidationKind.Async;

        if (RequiresSyncValidation(type))
            return NestedValidationKind.Sync;

        return NestedValidationKind.None;
    }

    private static bool RequiresAsyncValidation(ITypeSymbol type, Compilation compilation, HashSet<string> visitedTypes)
    {
        type = UnwrapNullable(type);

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

        foreach (var property in GetReadableProperties(namedType, compilation))
        {
            if (RequiresAsyncValidation(property.Type, compilation, visitedTypes))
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

    private static bool IsNullableValueType(ITypeSymbol type) =>
        type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;

    private static ITypeSymbol UnwrapNullable(ITypeSymbol type) =>
        IsNullableValueType(type) ? ((INamedTypeSymbol)type).TypeArguments[0] : type;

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
