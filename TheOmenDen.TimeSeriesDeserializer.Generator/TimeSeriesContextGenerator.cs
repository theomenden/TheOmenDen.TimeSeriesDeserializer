using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Linq;
using System.Text;
using TheOmenDen.TimeSeriesDeserializer.Generator.Shared;

namespace TheOmenDen.TimeSeriesDeserializer.Generator;

[Generator]
public sealed class TimeSeriesContextGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var recordDeclarations = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (s, _) => IsCandidate(s),
                transform: static (ctx, _) => GetTarget(ctx))
            .Where(static x => x is not null);

        var combined = recordDeclarations
            .Combine(context.CompilationProvider)
            .Select(static (pair, _) => GenerateContext(pair.Left!, pair.Right));

        context.RegisterSourceOutput(combined, static (ctx, source) =>
        {
            ctx.AddSource($"{source.ModelName}JsonContext.g.cs", SourceText.From(source.Source, Encoding.UTF8));
        });
    }

    private static bool IsCandidate(SyntaxNode node) => node is RecordDeclarationSyntax { AttributeLists.Count: > 0 };

    private static JsonContextTarget? GetTarget(GeneratorSyntaxContext context)
    {
        var record = (RecordDeclarationSyntax)context.Node;
        var symbol = context.SemanticModel.GetDeclaredSymbol(record);

        if (symbol is null) return null;

        if (!Enumerable.Any(symbol.GetAttributes(),
                attribute => attribute.AttributeClass?.Name == nameof(GenerateTimeSeriesContextAttribute))) { return null; }
        var ns = symbol.ContainingNamespace.ToDisplayString();
        return new JsonContextTarget(symbol.Name, ns);
    }

    private static GeneratedContext GenerateContext(JsonContextTarget target, Compilation compilation)
    {
        var code = $"""
                   using System.Text.Json;
                   using System.Text.Json.Serialization;
                   using TheOmenDen.TimeSeriesDeserializer.Deserialization.Models;
                   namespace {target.Namespace};
                   
                   [JsonSerializable(typeof(TimeSeriesItem<{target.ModelName}>))]
                   [JsonSerializable(typeof(Dictionary<int, TimeSeriesItem<{target.ModelName}>>))]
                   [JsonSourceGenerationOptions(
                        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
                        WriteIndented = false,
                        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                        GenerationMode = JsonSourceGenerationMode.Serialization)]
                        public partial class {target.ModelName}JsonContext : JsonSerializerContext;
                   """;

        return new GeneratedContext(target.ModelName, code);
    }
}