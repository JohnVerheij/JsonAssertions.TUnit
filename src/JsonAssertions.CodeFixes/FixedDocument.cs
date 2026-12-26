using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using JsonAssertions.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace JsonAssertions.CodeFixes;

/// <summary>A document in which reported comparisons are calls of <c>IsEquivalentJsonTo</c>, when the rest of it keeps its
/// meaning.</summary>
internal static class FixedDocument
{
    /// <summary>Gets the call that a diagnostic is on.</summary>
    /// <param name="root">The root of the document's tree.</param>
    /// <param name="diagnostic">The diagnostic.</param>
    /// <returns>The call.</returns>
    public static InvocationExpressionSyntax Call(SyntaxNode root, Diagnostic diagnostic)
        => root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<InvocationExpressionSyntax>()!;

    /// <summary>Rewrites reported calls and leaves those without a fix. As one call can have a fix only once another one is
    /// rewritten, those that are left get another turn for as long as a turn rewrites one.</summary>
    /// <param name="model">The document's semantic model.</param>
    /// <param name="calls">The calls, tracked by the document's root and in the order of the text.</param>
    /// <param name="cancellationToken">The fix's token.</param>
    /// <returns>The document with the new calls.</returns>
    public static async Task<SemanticModel> CreateAllAsync(SemanticModel model, IReadOnlyList<InvocationExpressionSyntax> calls, CancellationToken cancellationToken)
    {
        var (current, left) = await CreateMostAsync(model, calls, cancellationToken).ConfigureAwait(false);
        return left.Count is 0 || left.Count == calls.Count
            ? current
            : await CreateAllAsync(current, left, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Rewrites reported calls, each in one turn. They are rewritten together, so that the compiler reads the document
    /// once; when that cannot be, each part is, the second one in the document with the first. So two calls that together change
    /// what the code around both means do not both get a fix.</summary>
    /// <param name="model">The document's semantic model.</param>
    /// <param name="calls">The calls, tracked by the document's root and in the order of the text.</param>
    /// <param name="cancellationToken">The fix's token.</param>
    /// <returns>The document with the new calls, and the calls that it does not have, in the order of the text.</returns>
    private static async Task<(SemanticModel Model, IReadOnlyList<InvocationExpressionSyntax> Left)> CreateMostAsync(
        SemanticModel model,
        IReadOnlyList<InvocationExpressionSyntax> calls,
        CancellationToken cancellationToken)
    {
        var root = await model.SyntaxTree.GetRootAsync(cancellationToken).ConfigureAwait(false);
        if (await CreateAsync(model, [.. calls.Select(call => root.GetCurrentNode(call)!)], cancellationToken).ConfigureAwait(false) is { } rewritten)
        {
            return (rewritten, []);
        }

        if (calls.Count is 1)
        {
            return (model, calls);
        }

        var (first, second) = Parts(calls);
        var (half, leftOfFirst) = await CreateMostAsync(model, first, cancellationToken).ConfigureAwait(false);
        var (all, leftOfSecond) = await CreateMostAsync(half, second, cancellationToken).ConfigureAwait(false);
        return (all, [.. leftOfFirst.Concat(leftOfSecond).OrderBy(static call => call.SpanStart)]);
    }

    /// <summary>Divides calls: those with another one inside them come after the others, as nothing says yet what they are about.
    /// The first comparison of a chain is inside the next one. Without such a call it is half of them.</summary>
    /// <param name="calls">The calls, two or more.</param>
    /// <returns>Both parts, neither empty.</returns>
    private static (IReadOnlyList<InvocationExpressionSyntax> First, IReadOnlyList<InvocationExpressionSyntax> Second) Parts(IReadOnlyList<InvocationExpressionSyntax> calls)
    {
        var around = new HashSet<SyntaxNode>(calls.SelectMany(static call => call.Ancestors()));
        var parts = calls.ToLookup(around.Contains);
        return parts[true].Any()
            ? ([.. parts[false]], [.. parts[true]])
            : ([.. calls.Take(calls.Count / 2)], [.. calls.Skip(calls.Count / 2)]);
    }

    /// <summary>Rewrites reported calls.</summary>
    /// <param name="model">The document's semantic model.</param>
    /// <param name="calls">The calls, in the order of the text.</param>
    /// <param name="cancellationToken">The fix's token.</param>
    /// <returns>The document with the new calls, or <see langword="null"/> when one of them would not keep what the test says,
    /// when the compiler would report an error or a warning that it does not report now, such as for an assertion on a
    /// <c>JsonDocument</c> that a delegate gives, when the code around the calls would mean something else, or when one is
    /// inside another: nothing says yet what the outer one is about.</returns>
    public static async Task<SemanticModel?> CreateAsync(SemanticModel model, IReadOnlyList<InvocationExpressionSyntax> calls, CancellationToken cancellationToken)
    {
        var symbols = JsonSymbols.Create(model.Compilation)!;
        List<Rewrite> rewrites = [.. calls.Select(call => new Rewrite(call, model, symbols, cancellationToken))];
        if (Edits(calls, rewrites) is not { } edits)
        {
            return null;
        }

        var code = await EditedCode.CreateAsync(model, calls, edits, cancellationToken).ConfigureAwait(false);
        return rewrites.TrueForAll(rewrite => rewrite.IsTheAssertion(code) && rewrite.IsInKnownCode(code))
            && KeepsTheMeaning(rewrites, code, symbols)
            && rewrites.TrueForAll(rewrite => rewrite.CanBeUsed(code))
                ? code.Model
                : null;
    }

    /// <summary>Gets the edits for new calls.</summary>
    /// <param name="calls">The calls.</param>
    /// <param name="rewrites">The new call for each.</param>
    /// <returns>The edits, or <see langword="null"/> when a call has none or is inside another one.</returns>
    private static Dictionary<SyntaxNode, Func<SyntaxNode, SyntaxNode>>? Edits(IReadOnlyList<InvocationExpressionSyntax> calls, List<Rewrite> rewrites)
    {
        var all = new HashSet<SyntaxNode>(calls);
        return rewrites.TrueForAll(static rewrite => rewrite.AddEdits()) && !calls.Any(call => call.Ancestors().Any(all.Contains))
            ? rewrites.SelectMany(static rewrite => rewrite.Edits).ToDictionary(static edit => edit.Key, static edit => edit.Value)
            : null;
    }

    /// <summary>Whether the code around the calls keeps its meaning with the new assertions, and the compiler takes all of it. A
    /// member of a new assertion, such as <c>Because</c>, can be one of its own that does the same, when it is TUnit's or .NET's
    /// before and after.</summary>
    /// <param name="rewrites">The new calls.</param>
    /// <param name="code">The document with them.</param>
    /// <param name="symbols">The JSON types.</param>
    /// <returns>Whether it does.</returns>
    private static bool KeepsTheMeaning(IReadOnlyList<Rewrite> rewrites, EditedCode code, JsonSymbols symbols)
    {
        var assertions = new HashSet<SyntaxNode>(rewrites.SelectMany(static rewrite => rewrite.MembersOfTheAssertion));
        return code.Members.All(member => code.IsTheSame(member)
                || (assertions.Contains(member) && symbols.IsLibraryCode(code.Before(member)) && symbols.IsLibraryCode(code.After(member))))
            && code.Expressions.All(code.IsConvertedTheSame)
            && code.Items.All(code.GoesToTheSameAdd)
            && code.AddsNoDiagnostic();
    }
}
