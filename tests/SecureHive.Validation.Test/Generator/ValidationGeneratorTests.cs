using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using SecureHive.Validation.Generator;

namespace SecureHive.Validation.Test;

public sealed class ValidationGeneratorTests
{
    private static readonly MetadataReference[] _references =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Select(static path => MetadataReference.CreateFromFile(path))
        .ToArray();

    [Fact]
    public void Generate_NonPartialType_ReportsDiagnosticAtType()
    {
        // Arrange
        const string source = "[SecureHive.Validation.ValidatableObject] public class Request { }";

        // Act
        var (result, _) = Generate(source);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("SHVAL001", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Contains("Request", diagnostic.GetMessage());
        Assert.Equal("Request", source.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length));
        Assert.Empty(result.GeneratedTrees);
    }

    [Theory]
    [InlineData("class")]
    [InlineData("struct")]
    [InlineData("record")]
    [InlineData("record struct")]
    public void Generate_SupportedTypeShapes_ProducesCompilableValidation(string typeKeyword)
    {
        // Arrange
        var source = $$"""
            #nullable enable
            namespace Example
            {
                public partial class Container
                {
                    [SecureHive.Validation.ValidatableObject]
                    public partial {{typeKeyword}} Request
                    {
                        [SecureHive.Validation.Required]
                        public string? Name { get; set; }
                    }
                }
            }
            """;

        // Act
        var (result, compilation) = Generate(source);

        // Assert
        Assert.Empty(result.Diagnostics);
        Assert.Single(result.GeneratedTrees);
        Assert.Empty(compilation.GetDiagnostics(TestContext.Current.CancellationToken).Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning));
        var type = compilation.GetTypeByMetadataName("Example.Container+Request");
        Assert.NotNull(type);
        Assert.Contains(type.AllInterfaces, static symbol => symbol.ToDisplayString() == "SecureHive.Validation.IValidatableObject");
    }

    [Fact]
    public void Generate_SameTypeNameInDifferentNamespaces_ProducesDistinctSources()
    {
        // Arrange
        const string source = """
            namespace First { [SecureHive.Validation.ValidatableObject] public partial class Request { } }
            namespace Second { [SecureHive.Validation.ValidatableObject] public partial class Request { } }
            """;

        // Act
        var (result, compilation) = Generate(source);

        // Assert
        Assert.Empty(result.Diagnostics);
        Assert.Equal(2, result.GeneratedTrees.Length);
        Assert.Empty(compilation.GetDiagnostics(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Generate_UnannotatedType_ProducesNoSources()
    {
        // Arrange
        const string source = "public partial class Request { }";

        // Act
        var (result, compilation) = Generate(source);

        // Assert
        Assert.Empty(result.Diagnostics);
        Assert.Empty(result.GeneratedTrees);
        Assert.Empty(compilation.GetDiagnostics(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("Task", false)]
    [InlineData("Task", true)]
    [InlineData("ValueTask", false)]
    [InlineData("ValueTask", true)]
    public void Generate_AsynchronousHookSignatures_ProducesCompilableAsyncImplementation(string returnType, bool acceptsToken)
    {
        // Arrange
        var tokenParameter = acceptsToken ? ", System.Threading.CancellationToken token" : string.Empty;
        var source = $$"""
            [SecureHive.Validation.ValidatableObject]
            public partial class Request
            {
                [SecureHive.Validation.ValidationCustomization]
                private System.Threading.Tasks.{{returnType}} ValidateCustom(
                    SecureHive.Validation.ValidationContext context{{tokenParameter}})
                    => System.Threading.Tasks.{{returnType}}.CompletedTask;
            }
            """;

        // Act
        var (result, compilation) = Generate(source);

        // Assert
        Assert.Empty(result.Diagnostics);
        Assert.Empty(compilation.GetDiagnostics(TestContext.Current.CancellationToken));
        var type = compilation.GetTypeByMetadataName("Request");
        Assert.NotNull(type);
        Assert.Contains(type.AllInterfaces, static symbol => symbol.ToDisplayString() == "SecureHive.Validation.IAsyncValidatableObject");
        Assert.DoesNotContain(type.AllInterfaces, static symbol => symbol.ToDisplayString() == "SecureHive.Validation.IValidatableObject");
    }

    [Fact]
    public void Generate_MixedNestedGraph_ProducesCompilableAsyncParent()
    {
        // Arrange
        const string source = """
            #nullable enable
            using SecureHive.Validation;
            [ValidatableObject]
            public partial class Root
            {
                public Branch? Branch { get; set; }
                public Leaf Leaf { get; set; }
            }
            [ValidatableObject]
            public partial class Branch
            {
                public AsyncLeaf? Leaf { get; set; }
            }
            [ValidatableObject]
            public partial struct Leaf
            {
                [Required] public string? Name { get; set; }
            }
            [ValidatableObject]
            public partial class AsyncLeaf
            {
                [ValidationCustomization]
                private System.Threading.Tasks.Task ValidateCustom(ValidationContext context)
                    => System.Threading.Tasks.Task.CompletedTask;
            }
            """;

        // Act
        var (result, compilation) = Generate(source);

        // Assert
        Assert.Empty(result.Diagnostics);
        Assert.Equal(4, result.GeneratedTrees.Length);
        Assert.Empty(compilation.GetDiagnostics(TestContext.Current.CancellationToken));
        var type = compilation.GetTypeByMetadataName("Root");
        Assert.NotNull(type);
        Assert.Contains(type.AllInterfaces, static symbol => symbol.ToDisplayString() == "SecureHive.Validation.IAsyncValidatableObject");
    }

    private static (GeneratorDriverRunResult Result, Compilation Compilation) Generate(string source)
    {
        var compilation = CSharpCompilation.Create(
            "GeneratorTests",
            [CSharpSyntaxTree.ParseText(source)],
            _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new ValidationGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        return (driver.GetRunResult(), output);
    }
}
