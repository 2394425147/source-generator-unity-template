namespace SourceGeneratorUnity;

public sealed class SourceGenerationHelper
{
    public const string ExampleAttribute = """
                                           namespace SourceGeneratorUnity
                                           {
                                               [System.AttributeUsage(System.AttributeTargets.Class, Inherited = false)]
                                               internal sealed class ExampleAttribute : System.Attribute { }
                                           }
                                           """;
}
