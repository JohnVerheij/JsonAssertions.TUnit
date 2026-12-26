using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace JsonAssertions.CodeFixes;

/// <summary>A document in which one call is rewritten, next to the document as it was. The compiler reads both, so that a
/// fix can see whether the code around the call still means the same: the new call can give a lambda or a variable another
/// type, and with it another overload to the method, the constructor or the collection that takes it.</summary>
internal sealed class EditedCode
{
    /// <summary>How a symbol is written to compare it with one of the other document: in full, but without the nullable
    /// annotations.</summary>
    private static readonly SymbolDisplayFormat Format = SymbolDisplayFormat.CSharpErrorMessageFormat
        .RemoveMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    /// <summary>The document as it was.</summary>
    private readonly SemanticModel _before;

    /// <summary>The method or field around the call.</summary>
    private readonly MemberDeclarationSyntax _member;

    /// <summary>The nodes of <see cref="_member"/>, without those inside the call, each with the same node in the new
    /// document.</summary>
    private readonly Dictionary<SyntaxNode, SyntaxNode> _nodes;

    /// <summary>The fix's token.</summary>
    private readonly CancellationToken _cancellationToken;

    /// <summary>Creates the pair of documents.</summary>
    /// <param name="before">The document's semantic model.</param>
    /// <param name="call">The call that is rewritten.</param>
    /// <param name="after">The semantic model of the new document.</param>
    /// <param name="rewritten">The new call.</param>
    /// <param name="cancellationToken">The fix's token.</param>
    private EditedCode(SemanticModel before, SyntaxNode call, SemanticModel after, SyntaxNode rewritten, CancellationToken cancellationToken)
    {
        _before = before;
        Model = after;
        _member = MemberAround(call);
        _nodes = _member.DescendantNodesAndSelf(node => node != call)
            .Zip(MemberAround(rewritten).DescendantNodesAndSelf(node => node != rewritten), static (old, node) => (old, node))
            .ToDictionary(static pair => pair.old, static pair => pair.node);
        _cancellationToken = cancellationToken;
    }

    /// <summary>Gets the semantic model of the new document.</summary>
    public SemanticModel Model { get; }

    /// <summary>Gets the nodes around the call that each use a member: names, and what has no name, such as
    /// <c>new(...)</c> and <c>base(...)</c>. The other expressions give the member of a part of them once more.</summary>
    public IEnumerable<SyntaxNode> Members
        => _nodes.Keys.Where(static node => node is not (InvocationExpressionSyntax
            or MemberAccessExpressionSyntax
            or MemberBindingExpressionSyntax
            or ConditionalAccessExpressionSyntax
            or ParenthesizedExpressionSyntax
            or PostfixUnaryExpressionSyntax));

    /// <summary>Gets the items of the collection initializers around the call, each an argument of <c>Add</c>.</summary>
    public IEnumerable<ExpressionSyntax> Items
        => _nodes.Keys.OfType<ExpressionSyntax>().Where(static node => node.Parent.IsKind(SyntaxKind.CollectionInitializerExpression));

    /// <summary>Makes the edits.</summary>
    /// <param name="before">The document's semantic model.</param>
    /// <param name="call">The call that is rewritten.</param>
    /// <param name="edits">The new node for each old one inside the call.</param>
    /// <param name="cancellationToken">The fix's token.</param>
    /// <returns>Both documents.</returns>
    public static async Task<EditedCode> CreateAsync(
        SemanticModel before,
        SyntaxNode call,
        IReadOnlyDictionary<SyntaxNode, Func<SyntaxNode, SyntaxNode>> edits,
        CancellationToken cancellationToken)
    {
        var mark = new SyntaxAnnotation();
        var root = await before.SyntaxTree.GetRootAsync(cancellationToken).ConfigureAwait(false);
        var after = WithRoot(before, root.ReplaceNodes(
            edits.Keys.Append(call),
            (original, current) => edits.TryGetValue(original, out var edit) ? edit(current) : current.WithAdditionalAnnotations(mark)));
        var edited = await after.SyntaxTree.GetRootAsync(cancellationToken).ConfigureAwait(false);
        return new EditedCode(before, call, after, edited.GetAnnotatedNodes(mark).Single(), cancellationToken);
    }

    /// <summary>Gets the semantic model of a document with another root.</summary>
    /// <param name="model">The document's semantic model.</param>
    /// <param name="root">The new root.</param>
    /// <returns>The model.</returns>
    public static SemanticModel WithRoot(SemanticModel model, SyntaxNode root)
    {
        var tree = model.SyntaxTree.WithRootAndOptions(root, model.SyntaxTree.Options);
        return model.Compilation.ReplaceSyntaxTree(model.SyntaxTree, tree).GetSemanticModel(tree);
    }

    /// <summary>Gets the method or field around a call.</summary>
    /// <param name="call">The call.</param>
    /// <returns>Its declaration: of the class for a call in the arguments of its base class.</returns>
    private static MemberDeclarationSyntax MemberAround(SyntaxNode call) => call.FirstAncestorOrSelf<MemberDeclarationSyntax>()!;

    /// <summary>Gets what a node means now.</summary>
    /// <param name="node">The call or a node around it.</param>
    /// <returns>The member, or <see langword="null"/> for a node that is none or does not compile.</returns>
    public ISymbol? Before(SyntaxNode node) => _before.GetSymbolInfo(node, _cancellationToken).Symbol;

    /// <summary>Gets what a node means in the new document.</summary>
    /// <param name="node">The call or a node around it.</param>
    /// <returns>The member, or <see langword="null"/> for a node that is none or does not compile.</returns>
    public ISymbol? After(SyntaxNode node) => Model.GetSymbolInfo(_nodes[node], _cancellationToken).Symbol;

    /// <summary>Whether a node still uses the same member, apart from the types it is used with.</summary>
    /// <param name="node">One of <see cref="Members"/>.</param>
    /// <returns>Whether it does.</returns>
    public bool IsTheSame(SyntaxNode node)
        => HasSameName(Definition(Before(node)), Definition(After(node)));

    /// <summary>Whether an item of a collection initializer still goes to the same <c>Add</c>.</summary>
    /// <param name="item">One of <see cref="Items"/>.</param>
    /// <returns>Whether it does.</returns>
    public bool GoesToTheSameAdd(ExpressionSyntax item)
        => HasSameName(
            Definition(_before.GetCollectionInitializerSymbolInfo(item, _cancellationToken).Symbol),
            Definition(Model.GetCollectionInitializerSymbolInfo(Rewrite.Typed<ExpressionSyntax>(_nodes[item]), _cancellationToken).Symbol));

    /// <summary>Whether a call is one of the same method with the same types.</summary>
    /// <param name="call">A call around the call that is rewritten.</param>
    /// <returns>Whether it is.</returns>
    public bool HasTheSameTypes(InvocationExpressionSyntax call) => HasSameName(Before(call), After(call));

    /// <summary>Whether the place of an expression takes it as a value of the same type.</summary>
    /// <param name="expression">The call or an expression around it.</param>
    /// <returns>Whether it does.</returns>
    public bool HasTheSameUse(ExpressionSyntax expression)
        => HasSameName(
            _before.GetTypeInfo(expression, _cancellationToken).ConvertedType,
            Model.GetTypeInfo(_nodes[expression], _cancellationToken).ConvertedType);

    /// <summary>Whether the compiler reports no error and no warning that it does not report now, in the method or field
    /// around the call.</summary>
    /// <returns>Whether that is so.</returns>
    public bool AddsNoDiagnostic()
    {
        var before = Reported(_before, _member);
        return !Reported(Model, _nodes[_member]).Any(after => after.Skip(before[after.Key].Count()).Any());
    }

    /// <summary>Gets the errors and warnings of the compiler in a part of a document.</summary>
    /// <param name="model">The document's semantic model.</param>
    /// <param name="node">The part.</param>
    /// <returns>The errors and warnings, by ID.</returns>
    private ILookup<string, Diagnostic> Reported(SemanticModel model, SyntaxNode node)
        => model.GetDiagnostics(node.Span, _cancellationToken)
            .Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning)
            .ToLookup(static diagnostic => diagnostic.Id, StringComparer.Ordinal);

    /// <summary>Gets the declaration of a member, without the types it is used with.</summary>
    /// <param name="member">The member.</param>
    /// <returns>The declaration.</returns>
    private static ISymbol? Definition(ISymbol? member)
        => (member is IMethodSymbol { ReducedFrom: { } extension } ? extension : member)?.OriginalDefinition;

    /// <summary>Whether two symbols are the same one, each in its own document. They are compared as text: the compiler makes
    /// new symbols for the code of the test each time.</summary>
    /// <param name="before">The one in the document as it was.</param>
    /// <param name="after">The one in the new document.</param>
    /// <returns>Whether they are, also when there is none in both.</returns>
    private static bool HasSameName(ISymbol? before, ISymbol? after)
        => string.Equals(before?.ToDisplayString(Format), after?.ToDisplayString(Format), StringComparison.Ordinal);
}
