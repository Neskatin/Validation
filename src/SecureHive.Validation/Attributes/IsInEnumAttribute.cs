namespace SecureHive.Validation;

/// <summary>
/// Validates that a value is valid for an enum type.
/// </summary>
public sealed class IsInEnumAttribute : ValidationAttribute
{
    /// <inheritdoc />
    public override void Validate<TPropertyType>(ValidationContext context, TPropertyType value, string propertyName)
    {
        if (value is null)
            return;

        var enumType = Nullable.GetUnderlyingType(typeof(TPropertyType)) ?? typeof(TPropertyType);
        if (enumType.IsEnum && IsValidEnumValue(enumType, value))
            return;

        context.ValidationFailed(
            propertyName,
            Code ?? "Validation.IsInEnum",
            Description ?? "The {DisplayName} field has a range of values which does not include '{Value}'."
        );
    }

    /// <inheritdoc />
    public override void AddMetaData(Dictionary<string, object?> meta)
    {
    }

    private static bool IsValidEnumValue(Type enumType, object value)
    {
        if (Enum.IsDefined(enumType, value))
            return true;

        if (!enumType.IsDefined(typeof(FlagsAttribute), inherit: false))
            return false;

        var valueBits = ToUInt64(value);
        var definedBits = 0UL;

        foreach (var definedValue in Enum.GetValuesAsUnderlyingType(enumType))
        {
            definedBits |= ToUInt64(definedValue);
        }

        return (valueBits & ~definedBits) == 0;
    }

    private static ulong ToUInt64(object value)
    {
        var type = value.GetType();
        var underlyingType = type.IsEnum ? Enum.GetUnderlyingType(type) : type;

        return Type.GetTypeCode(underlyingType) switch
        {
            TypeCode.SByte => unchecked((ulong)Convert.ToSByte(value, System.Globalization.CultureInfo.InvariantCulture)),
            TypeCode.Int16 => unchecked((ulong)Convert.ToInt16(value, System.Globalization.CultureInfo.InvariantCulture)),
            TypeCode.Int32 => unchecked((ulong)Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture)),
            TypeCode.Int64 => unchecked((ulong)Convert.ToInt64(value, System.Globalization.CultureInfo.InvariantCulture)),
            TypeCode.Byte => Convert.ToByte(value, System.Globalization.CultureInfo.InvariantCulture),
            TypeCode.UInt16 => Convert.ToUInt16(value, System.Globalization.CultureInfo.InvariantCulture),
            TypeCode.UInt32 => Convert.ToUInt32(value, System.Globalization.CultureInfo.InvariantCulture),
            TypeCode.UInt64 => Convert.ToUInt64(value, System.Globalization.CultureInfo.InvariantCulture),
            _ => throw new ArgumentException("Value must be an enum value.", nameof(value))
        };
    }
}
