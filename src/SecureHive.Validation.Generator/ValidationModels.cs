using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace SecureHive.Validation.Generator;

public sealed partial class ValidationGenerator
{
    private sealed class ValidationType
    {
        public ValidationType(
            string name,
            string? @namespace,
            ImmutableArray<ContainingType> containingTypes,
            string typeKeyword,
            bool isPartial,
            CustomizationMethod? customizationMethod,
            ImmutableArray<ValidationProperty> properties,
            Location? location,
            string hintName
        )
        {
            Name = name;
            Namespace = @namespace;
            ContainingTypes = containingTypes;
            TypeKeyword = typeKeyword;
            IsPartial = isPartial;
            CustomizationMethod = customizationMethod;
            Properties = properties;
            RequiresAsync = customizationMethod is { IsAsync: true } ||
                properties.Any(static property => property.NestedValidation == NestedValidationKind.Async);
            Location = location;
            HintName = hintName;
        }

        public string Name { get; }

        public string? Namespace { get; }

        public ImmutableArray<ContainingType> ContainingTypes { get; }

        public string TypeKeyword { get; }

        public bool IsPartial { get; }

        public CustomizationMethod? CustomizationMethod { get; }

        public ImmutableArray<ValidationProperty> Properties { get; }

        public bool RequiresAsync { get; }

        public Location? Location { get; }

        public string HintName { get; }
    }

    private sealed class ContainingType
    {
        public ContainingType(string name, string typeKeyword)
        {
            Name = name;
            TypeKeyword = typeKeyword;
        }

        public string Name { get; }

        public string TypeKeyword { get; }
    }

    private sealed class CustomizationMethod
    {
        public CustomizationMethod(string name, bool isAsync, bool hasCancellationToken)
        {
            Name = name;
            IsAsync = isAsync;
            HasCancellationToken = hasCancellationToken;
        }

        public string Name { get; }

        public bool IsAsync { get; }

        public bool HasCancellationToken { get; }
    }

    private sealed class ValidationProperty
    {
        public ValidationProperty(
            string name,
            DisplayNameAttributeSource? displayName,
            string? dataClassification,
            ImmutableArray<ValidationAttributeSource> attributes,
            NestedValidationKind nestedValidation,
            bool canBeNull,
            bool isNullableValueType
        )
        {
            Name = name;
            DisplayName = displayName;
            DataClassification = dataClassification;
            Attributes = attributes;
            NestedValidation = nestedValidation;
            CanBeNull = canBeNull;
            IsNullableValueType = isNullableValueType;
        }

        public string Name { get; }

        public DisplayNameAttributeSource? DisplayName { get; }

        public string? DataClassification { get; }

        public ImmutableArray<ValidationAttributeSource> Attributes { get; }

        public NestedValidationKind NestedValidation { get; }

        public bool CanBeNull { get; }

        public bool IsNullableValueType { get; }
    }

    private enum NestedValidationKind
    {
        None,
        Sync,
        Async
    }

    private sealed class DisplayNameAttributeSource
    {
        public DisplayNameAttributeSource(string expression)
        {
            Expression = expression;
        }

        public string Expression { get; }

        public string? ResourceKeyExpression { get; set; }
    }

    private sealed class ValidationAttributeSource
    {
        public ValidationAttributeSource(
            string variableName,
            string creation,
            string? comparisonExpression
        )
        {
            VariableName = variableName;
            Creation = creation;
            ComparisonExpression = comparisonExpression;
        }

        public string VariableName { get; }

        public string Creation { get; }

        public string? ComparisonExpression { get; }
    }
}
