using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using JsonAssertions.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

namespace JsonAssertions.CodeFixes;

/// <summary>
/// Fixes <c>JSONA001</c> and <c>JSONA002</c>: the comparison becomes <c>IsEquivalentJsonTo</c>. A <c>JsonDocument</c> is
/// compared by its root element, and an <c>IsEquivalentTo</c> that allows the items of an array in any order keeps doing so
/// with <c>IgnoreArrayOrder()</c>. No fix is offered where <see cref="Rewrite.CreateAsync"/> has none.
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
            if (await Rewrite.CreateAsync(model!, Rewrite.Call(root!, diagnostic), context.CancellationToken).ConfigureAwait(false) is { } rewritten)
            {
                context.RegisterCodeFix(
                    CodeAction.Create(Title, token => WithTheCodeOfAsync(context.Document, rewritten, token), Title),
                    diagnostic);
            }
        }
    }

    /// <summary>Fixes the diagnostics of a document one after the other, and leaves those without a fix. Each fix is checked on
    /// the document with the fixes before it, as two of them can change together what a call around both means.</summary>
    /// <param name="context">The context of the fix-all.</param>
    /// <param name="document">The document.</param>
    /// <param name="diagnostics">Its diagnostics.</param>
    /// <returns>The fixed document.</returns>
    private static async Task<Document?> FixAllAsync(FixAllContext context, Document document, ImmutableArray<Diagnostic> diagnostics)
    {
        var root = await document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var model = await document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        var calls = diagnostics.Select(diagnostic => Rewrite.Call(root!, diagnostic)).OrderBy(static call => call.SpanStart).ToList();
        var rewritten = EditedCode.WithRoot(model!, root!.TrackNodes(calls));
        foreach (var call in calls)
        {
            var current = await rewritten.SyntaxTree.GetRootAsync(context.CancellationToken).ConfigureAwait(false);
            rewritten = await Rewrite.CreateAsync(rewritten, current.GetCurrentNode(call)!, context.CancellationToken).ConfigureAwait(false) ?? rewritten;
        }

        return await WithTheCodeOfAsync(document, rewritten, context.CancellationToken).ConfigureAwait(false);
    }

    /// <summary>Gets a document with the code of a fix.</summary>
    /// <param name="document">The document.</param>
    /// <param name="rewritten">The semantic model of the code.</param>
    /// <param name="cancellationToken">The fix's token.</param>
    /// <returns>The fixed document.</returns>
    private static async Task<Document> WithTheCodeOfAsync(Document document, SemanticModel rewritten, CancellationToken cancellationToken)
        => document.WithSyntaxRoot(await rewritten.SyntaxTree.GetRootAsync(cancellationToken).ConfigureAwait(false));
}
