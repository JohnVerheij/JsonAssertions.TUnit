using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading.Tasks;
using JsonAssertions.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

namespace JsonAssertions.CodeFixes;

/// <summary>
/// Fixes <c>JSONA001</c> and <c>JSONA002</c>: the comparison becomes <c>IsEquivalentJsonTo</c>. A <c>JsonDocument</c> is
/// compared by its root element, and an <c>IsEquivalentTo</c> that allows the items of an array in any order keeps doing so
/// with <c>IgnoreArrayOrder()</c>. No fix is offered where <see cref="Rewrite.Create"/> has none.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(IsEquivalentJsonToCodeFixProvider))]
[Shared]
public sealed class IsEquivalentJsonToCodeFixProvider : CodeFixProvider
{
    /// <summary>The title of the code action, also its equivalence key.</summary>
    private const string Title = "Use IsEquivalentJsonTo";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        [JsonDiagnostics.ParsedJsonComparisonId, JsonDiagnostics.DeepEqualsIsTrueId];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => FixAllProvider.Create(FixAllAsync);

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var model = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        foreach (var diagnostic in context.Diagnostics)
        {
            if (Rewrite.Create(root!, model!, diagnostic, context.CancellationToken) is { } rewrite)
            {
                context.RegisterCodeFix(
                    CodeAction.Create(Title, _ => Task.FromResult(Apply(context.Document, root!, [rewrite])), Title),
                    diagnostic);
            }
        }
    }

    /// <summary>Fixes the diagnostics of a document in one edit, and leaves those without a fix.</summary>
    /// <param name="context">The context of the fix-all.</param>
    /// <param name="document">The document.</param>
    /// <param name="diagnostics">Its diagnostics.</param>
    /// <returns>The fixed document.</returns>
    private static async Task<Document?> FixAllAsync(FixAllContext context, Document document, ImmutableArray<Diagnostic> diagnostics)
    {
        var root = await document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var model = await document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        return Apply(document, root!, diagnostics.Select(diagnostic => Rewrite.Create(root!, model!, diagnostic, context.CancellationToken)).OfType<Rewrite>());
    }

    /// <summary>Makes the edits of a number of fixes.</summary>
    /// <param name="document">The document.</param>
    /// <param name="root">The root of its tree.</param>
    /// <param name="rewrites">The fixes.</param>
    /// <returns>The fixed document.</returns>
    private static Document Apply(Document document, SyntaxNode root, IEnumerable<Rewrite> rewrites)
    {
        var edits = rewrites.SelectMany(static rewrite => rewrite.Nodes, static (rewrite, node) => (rewrite, node))
            .ToDictionary(static edit => edit.node, static edit => edit.rewrite);
        return document.WithSyntaxRoot(root.ReplaceNodes(edits.Keys, (original, current) => edits[original].Replace(original, current)));
    }
}
