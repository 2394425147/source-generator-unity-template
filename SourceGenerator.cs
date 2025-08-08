using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace SourceGeneratorUnity;

[Generator(LanguageNames.CSharp)]
public class SourceGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext ctx)
    {
        // Add the marker attribute
        ctx.RegisterPostInitializationOutput(static context =>
        {
            context.AddSource("ExampleAttribute.g.cs",
                              SourceText.From(SourceGenerationHelper.ExampleAttribute, Encoding.UTF8));
        });

        var classDeclarations = ctx.SyntaxProvider
                                   .ForAttributeWithMetadataName(
                                       "SourceGeneratorUnity.ExampleAttribute",
                                       predicate: static (node, _) => IsSyntaxTargetForGeneration(node),
                                       transform: static (ctx,  _) => GetSemanticTargetForGeneration(ctx))
                                   .Where(m => m.IsNotNull);

        var compilationAndClasses = ctx.CompilationProvider.Combine(classDeclarations.Collect());

        ctx.RegisterSourceOutput(compilationAndClasses, static (spc, source) => GenerateSource(source.Left, source.Right, spc));
    }

    private static bool IsSyntaxTargetForGeneration(SyntaxNode node) =>
        node is ClassDeclarationSyntax { AttributeLists.Count: > 0 };

    private static MarkedClassData GetSemanticTargetForGeneration(GeneratorAttributeSyntaxContext ctx)
    {
        if (ctx.TargetNode is not ClassDeclarationSyntax classDeclaration)
            return new MarkedClassData(null, null);

        var attribute = ctx.Attributes.FirstOrDefault(a => a.AttributeClass?.Name == "ExampleAttribute");
        return new MarkedClassData(classDeclaration, attribute);
    }

    private static void GenerateSource(Compilation                     compilation,
                                       ImmutableArray<MarkedClassData> classes,
                                       SourceProductionContext         spc)
    {
        foreach (var classData in classes)
        {
            var className     = classData.Declaration.Identifier.Text;
            var namespaceName = GetNamespace(classData.Declaration);

            var source = $$"""
                           using System;
                           namespace {{namespaceName}}
                           {
                               public partial class {{className}}
                               {
                                   public string GeneratedProperty { get; set; } = "Hello, World!";
                               }
                           }
                           """;
            var fileName = $"{className}.g.cs";
            spc.AddSource(fileName, SourceText.From(source, Encoding.UTF8));
        }

        spc.AddSource("Debug.g.cs", SourceText.From("// Hello world!", Encoding.UTF8));
    }

    private static string GetNamespace(ClassDeclarationSyntax classDeclaration)
    {
        var parent = classDeclaration.Parent;

        while (parent != null)
        {
            switch (parent)
            {
                case NamespaceDeclarationSyntax namespaceDeclaration:
                    return namespaceDeclaration.Name.ToString();
                case FileScopedNamespaceDeclarationSyntax fileScopedNamespace:
                    return fileScopedNamespace.Name.ToString();
                case CompilationUnitSyntax:
                    return string.Empty; // Global namespace
            }

            parent = parent.Parent;
        }

        return string.Empty; // Fallback to global namespace
    }
}

internal record MarkedClassData(ClassDeclarationSyntax Declaration, AttributeData Attribute)
{
    public ClassDeclarationSyntax Declaration { get; } = Declaration;
    public AttributeData          Attribute   { get; } = Attribute;

    public bool IsNotNull => Declaration is not null && Attribute is not null;
}
