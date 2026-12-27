namespace SecureHive.Validation.Test;

public sealed class IsInEnumAttributeTests
{
    [Fact]
    public void Validate_DefinedEnum_AddsNoError()
    {
        // Arrange
        var attribute = new IsInEnumAttribute();

        // Act
        var context = AttributeTestHelper.Validate(attribute, Status.Active);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Fact]
    public void Validate_NullableEnum_AddsNoError()
    {
        // Arrange
        var attribute = new IsInEnumAttribute();
        Status? value = Status.Inactive;

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Fact]
    public void Validate_CombinedFlags_AddsNoError()
    {
        // Arrange
        var attribute = new IsInEnumAttribute();

        // Act
        var context = AttributeTestHelper.Validate(attribute, Permissions.Read | Permissions.Write);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Theory]
    [InlineData(42)]
    [InlineData("Active")]
    public void Validate_NonEnumType_AddsError(object value)
    {
        // Arrange
        var attribute = new IsInEnumAttribute();

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Single(context.Errors);
    }

    [Fact]
    public void Validate_UndefinedEnum_AddsError()
    {
        // Arrange
        var attribute = new IsInEnumAttribute();

        // Act
        var context = AttributeTestHelper.Validate(attribute, (Status)42);

        // Assert
        Assert.Single(context.Errors);
    }

    [Fact]
    public void Validate_NullEnum_AddsNoError()
    {
        // Arrange
        var attribute = new IsInEnumAttribute();

        // Act
        var context = AttributeTestHelper.Validate<Status?>(attribute, null);

        // Assert
        Assert.Empty(context.Errors);
    }

    [Theory]
    [InlineData((Permissions)4)]
    [InlineData(Permissions.Read | (Permissions)4)]
    public void Validate_FlagsWithUnknownBits_AddsError(Permissions value)
    {
        // Arrange
        var attribute = new IsInEnumAttribute();

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Single(context.Errors);
    }

    [Theory]
    [InlineData(SignedPermissions.High | SignedPermissions.Read, false)]
    [InlineData((SignedPermissions)(-1), true)]
    [InlineData((SignedPermissions)0, false)]
    public void Validate_SignedFlags_HandlesSignBitAndUndefinedZero(SignedPermissions value, bool expectedError)
    {
        // Arrange
        var attribute = new IsInEnumAttribute();

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Equal(expectedError, context.Errors.Count > 0);
    }

    [Theory]
    [InlineData(WidePermissions.High | WidePermissions.Read, false)]
    [InlineData(WidePermissions.High | (WidePermissions)2, true)]
    public void Validate_UnsignedFlags_HandlesHighestBit(WidePermissions value, bool expectedError)
    {
        // Arrange
        var attribute = new IsInEnumAttribute();

        // Act
        var context = AttributeTestHelper.Validate(attribute, value);

        // Assert
        Assert.Equal(expectedError, context.Errors.Count > 0);
    }

    private enum Status
    {
        Inactive,
        Active
    }

    [Flags]
    public enum Permissions : byte
    {
        None = 0,
        Read = 1,
        Write = 2
    }

    [Flags]
    public enum SignedPermissions : long
    {
        Read = 1,
        High = long.MinValue
    }

    [Flags]
    public enum WidePermissions : ulong
    {
        Read = 1,
        High = 1UL << 63
    }
}
