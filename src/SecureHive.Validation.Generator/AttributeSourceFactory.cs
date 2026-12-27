using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace SecureHive.Validation.Generator;

public sealed partial class ValidationGenerator
{
    private static DisplayNameAttributeSource? GetDisplayNameSource(IPropertySymbol property)
    {
        foreach (var attribute in property.GetAttributes())
        {
            var attributeName = attribute.AttributeClass?.ToDisplayString();

            if (attributeName is DisplayNameAttributeName or CustomDisplayNameAttributeName)
            {
                var displayName = GetConstructorStringValue(attribute, 0);
                if (displayName is not null)
                {
                    var resourceKey = attributeName == CustomDisplayNameAttributeName
                        ? attribute.NamedArguments.FirstOrDefault(static argument => argument.Key == "ResourceKey").Value.Value as string
                        : null;
                    return new(SymbolDisplay.FormatLiteral(displayName, true))
                    {
                        ResourceKeyExpression = resourceKey is null ? null : SymbolDisplay.FormatLiteral(resourceKey, true)
                    };
                }
            }
        }

        return null;
    }

    private static string? GetDataClassification(IPropertySymbol property)
    {
        foreach (var attribute in property.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() == DataClassificationAttributeName)
                return attribute.ConstructorArguments.Length == 1
                    ? ToLiteralExpression(attribute.ConstructorArguments[0])
                    : null;
        }

        return null;
    }

    private static bool InheritsFrom(INamedTypeSymbol? symbol, string metadataName)
    {
        while (symbol is not null)
        {
            if (symbol.ToDisplayString() == metadataName)
                return true;

            symbol = symbol.BaseType;
        }

        return false;
    }

    private static string? ToAttributeCreation(AttributeData attribute)
    {
        if (attribute.AttributeClass is null)
            return null;

        var arguments = new List<string>();

        foreach (var constructorArgument in attribute.ConstructorArguments)
        {
            var expression = ToLiteralExpression(constructorArgument);

            if (expression is null)
                return null;

            arguments.Add(expression);
        }

        var builder = new StringBuilder();
        builder.Append("new global::");
        builder.Append(attribute.AttributeClass.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", string.Empty));
        builder.Append('(');
        builder.Append(string.Join(", ", arguments));
        builder.Append(')');

        if (attribute.NamedArguments.Length > 0)
        {
            builder.Append(" { ");

            for (var i = 0; i < attribute.NamedArguments.Length; i++)
            {
                var namedArgument = attribute.NamedArguments[i];
                var expression = ToLiteralExpression(namedArgument.Value);

                if (expression is null)
                    return null;

                if (i > 0)
                    builder.Append(", ");

                builder.Append(namedArgument.Key);
                builder.Append(" = ");
                builder.Append(expression);
            }

            builder.Append(" }");
        }

        return builder.ToString();
    }

    private static string? ToAttributeCreation(AttributeData attribute, IPropertySymbol property)
    {
        if (attribute.AttributeClass?.ToDisplayString() == RegexAttributeName &&
            attribute.ConstructorArguments.Length == 2 &&
            attribute.ConstructorArguments[0].Value is INamedTypeSymbol regexFactoryType &&
            attribute.ConstructorArguments[1].Value is string regexFactoryName)
        {
            var regexFactory = regexFactoryType
                .GetMembers(regexFactoryName)
                .OfType<IMethodSymbol>()
                .FirstOrDefault(method =>
                    method.IsStatic &&
                    method.Parameters.Length == 0 &&
                    method.ReturnType.ToDisplayString() == "System.Text.RegularExpressions.Regex" &&
                    IsRegexFactoryAccessible(method, property)
                );

            if (regexFactory is not null)
            {
                var containingType = regexFactory.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                var factoryCall = SymbolEqualityComparer.Default.Equals(regexFactory.ContainingType, property.ContainingType)
                    ? $"{regexFactory.Name}()"
                    : $"{containingType}.{regexFactory.Name}()";
                var creation = $"new global::SecureHive.Validation.RegexAttribute({factoryCall})";
                var namedArguments = new List<string>();

                foreach (var argument in attribute.NamedArguments)
                {
                    var expression = ToLiteralExpression(argument.Value);
                    if (expression is null)
                        return null;

                    namedArguments.Add($"{argument.Key} = {expression}");
                }

                return namedArguments.Count == 0
                    ? creation
                    : creation + " { " + string.Join(", ", namedArguments) + " }";
            }

            return null;
        }

        if (attribute.AttributeClass?.ToDisplayString() == InEnumAttributeName &&
            attribute.ConstructorArguments.Length == 1 &&
            attribute.ConstructorArguments[0].Value is INamedTypeSymbol enumType)
        {
            var values = enumType
                .GetMembers()
                .OfType<IFieldSymbol>()
                .Where(static field => field.HasConstantValue)
                .Select(static field => field.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));

            return $"new global::SecureHive.Validation.InEnumAttribute({string.Join(", ", values)})";
        }

        return ToAttributeCreation(attribute);
    }

    private static string? ToLiteralExpression(TypedConstant constant)
    {
        if (constant.IsNull)
            return "null";

        if (constant.Kind == TypedConstantKind.Array)
        {
            var elementType = constant.Type is IArrayTypeSymbol arrayType
                ? arrayType.ElementType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                : "object";
            var values = new List<string>();

            foreach (var value in constant.Values)
            {
                var expression = ToLiteralExpression(value);

                if (expression is null)
                    return null;

                values.Add(expression);
            }

            return $"new {elementType}[] {{ {string.Join(", ", values)} }}";
        }

        return constant.Value switch
        {
            ITypeSymbol value => $"typeof({value.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})",
            _ when constant.Type?.TypeKind == TypeKind.Enum && constant.Value is not null
                => $"({constant.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}){Convert.ToString(constant.Value, System.Globalization.CultureInfo.InvariantCulture)}",
            string value => SymbolDisplay.FormatLiteral(value, true),
            char value => SymbolDisplay.FormatLiteral(value, true),
            bool value => value ? "true" : "false",
            byte value => value.ToString(System.Globalization.CultureInfo.InvariantCulture),
            sbyte value => value.ToString(System.Globalization.CultureInfo.InvariantCulture),
            short value => value.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ushort value => value.ToString(System.Globalization.CultureInfo.InvariantCulture),
            int value => value.ToString(System.Globalization.CultureInfo.InvariantCulture),
            uint value => value.ToString(System.Globalization.CultureInfo.InvariantCulture) + "U",
            long value => value.ToString(System.Globalization.CultureInfo.InvariantCulture) + "L",
            ulong value => value.ToString(System.Globalization.CultureInfo.InvariantCulture) + "UL",
            float value => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "F",
            double value => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "D",
            decimal value => value.ToString(System.Globalization.CultureInfo.InvariantCulture) + "M",
            _ => null
        };
    }

    private static string? GetConstructorStringValue(AttributeData attribute, int index) =>
        attribute.ConstructorArguments.Length > index && attribute.ConstructorArguments[index].Value is string value
            ? value
            : null;

    private static bool IsRegexFactoryAccessible(IMethodSymbol method, IPropertySymbol property)
    {
        if (SymbolEqualityComparer.Default.Equals(method.ContainingType, property.ContainingType))
            return true;

        return method.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal;
    }
}
