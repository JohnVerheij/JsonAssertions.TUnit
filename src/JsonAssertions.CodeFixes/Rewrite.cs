using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using JsonAssertions.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Simplification;
using Microsoft.CodeAnalysis.Text;

namespace JsonAssertions.CodeFixes;

/// <summary>The edits that turn a reported comparison into a call of <c>IsEquivalentJsonTo</c>: a new node for each old
/// one.</summary>
/// <param name="model">The document's semantic model.</param>
/// <param name="cancellationToken">The fix's token.</param>
internal sealed class Rewrite(SemanticModel model, CancellationToken cancellationToken)
{
    /// <summary>The name of the assertion.</summary>
    private const string AssertionName = "IsEquivalentJsonTo";

    /// <summary>The full name of <c>JsonNode</c>, which the workspace shortens where the file allows it.</summary>
    private const string NodeType = "global::System.Text.Json.Nodes.JsonNode";

    /// <summary>The edits, each by the node it replaces. An edit gets that node with the edits inside it made.</summary>
    private readonly Dictionary<SyntaxNode, Func<SyntaxNode, SyntaxNode>> _edits = [];

    /// <summary>Whether the asserted value becomes another one: the node instead of the <see langword="bool"/> of
    /// <c>DeepEquals</c>, or the root element instead of the <c>JsonDocument</c>.</summary>
    private bool _changesValue;

    /// <summary>Gets the nodes to replace.</summary>
    public IEnumerable<SyntaxNode> Nodes => _edits.Keys;

    /// <summary>Gets the new node for an old one.</summary>
    /// <param name="original">One of <see cref="Nodes"/>.</param>
    /// <param name="current">The same node with the edits inside it made.</param>
    /// <returns>The new node.</returns>
    public SyntaxNode Replace(SyntaxNode original, SyntaxNode current) => _edits[original](current);

    /// <summary>Adds an edit.</summary>
    /// <typeparam name="TNode">The type of the node.</typeparam>
    /// <param name="node">The node to replace.</param>
    /// <param name="change">Gets the new node from the old one, with the edits inside it made.</param>
    private void Edit<TNode>(TNode node, Func<TNode, SyntaxNode> change)
        where TNode : SyntaxNode
        => _edits[node] = current => change(Typed<TNode>(current));

    /// <summary>Gets a node by its own type.</summary>
    /// <typeparam name="TNode">The type of the node.</typeparam>
    /// <param name="node">The node.</param>
    /// <returns>The node.</returns>
    private static TNode Typed<TNode>(SyntaxNode node)
        where TNode : SyntaxNode
        => node.DescendantNodesAndSelf().OfType<TNode>().First();

    /// <summary>Makes the edits for a diagnostic.</summary>
    /// <param name="root">The root of the document's tree.</param>
    /// <param name="model">The document's semantic model.</param>
    /// <param name="diagnostic">The diagnostic.</param>
    /// <param name="cancellationToken">The fix's token.</param>
    /// <returns>The edits, or <see langword="null"/> when a comment or directive would be lost, when a <c>JsonDocument</c>
    /// can be <see langword="null"/>, when the rewritten assertion would not compile, such as one on a <c>JsonDocument</c>
    /// that a delegate gives, or when what comes after it would mean something else.</returns>
    public static Rewrite? Create(SyntaxNode root, SemanticModel model, Diagnostic diagnostic, CancellationToken cancellationToken)
    {
        var call = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        if (call.Expression is not MemberAccessExpressionSyntax member)
        {
            return null;
        }

        var symbols = JsonSymbols.Create(model.Compilation)!;
        var operation = Enumerable.Repeat(model.GetOperation(call, cancellationToken), 1).OfType<IInvocationOperation>().Single();
        var rewrite = new Rewrite(model, cancellationToken);
        rewrite.Edit(member.Name, static name => SyntaxFactory.IdentifierName(AssertionName).WithTriviaFrom(name));
        var isComplete = ParsedJsonComparison.Read(operation, symbols) is { } comparison
            ? rewrite.AddComparison(call, operation, comparison, symbols)
            : rewrite.AddDeepEquals(call, DeepEqualsAssertion.Read(operation, symbols)!);
        return isComplete && rewrite.Compiles(call) ? rewrite : null;
    }

    /// <summary>Adds the edits for <c>IsEqualTo</c> or <c>IsEquivalentTo</c>: only the expected value stays an argument, and
    /// a <c>JsonDocument</c> on either side becomes its root element.</summary>
    /// <param name="call">The call.</param>
    /// <param name="operation">The call as an operation.</param>
    /// <param name="comparison">What the call compares.</param>
    /// <param name="symbols">The JSON types.</param>
    /// <returns>Whether every comment and directive is kept, and no document can be <see langword="null"/>.</returns>
    private bool AddComparison(InvocationExpressionSyntax call, IInvocationOperation operation, ParsedJsonComparison comparison, JsonSymbols symbols)
    {
        var expected = Written(comparison.Expected);
        var position = call.ArgumentList.Arguments.IndexOf(expected);
        var isDocument = symbols.IsDocument(JsonSymbols.Written(comparison.Expected.Value).Type);
        var canRead = !isDocument || !CanBeNull(expected.Expression);
        Edit(call.ArgumentList, list => Arguments(list, position, isDocument, comparison.IgnoresArrayOrder));
        if (JsonSymbols.Written(JsonSymbols.Argument(operation, 0).Value) is IInvocationOperation that
            && symbols.IsAssertThat(that)
            && JsonSymbols.Argument(that, 0) is var asserted
            && symbols.IsDocument(JsonSymbols.Written(asserted.Value).Type))
        {
            var document = Written(asserted).Expression;
            canRead &= !CanBeNull(document);
            _changesValue = true;
            Edit(document, RootElement);
        }

        return canRead && !HasCommentOutside(call.ArgumentList, expected.FullSpan);
    }

    /// <summary>Adds the edits for <c>IsTrue()</c> after <c>DeepEquals</c>: the assertion is on the first of the two values,
    /// and the second is its argument.</summary>
    /// <param name="call">The call of <c>IsTrue</c>.</param>
    /// <param name="assertion">The assertion.</param>
    /// <returns>Whether every comment and directive is kept, and the values are still read in an order that gives the same
    /// ones.</returns>
    private bool AddDeepEquals(InvocationExpressionSyntax call, DeepEqualsAssertion assertion)
    {
        var deepEquals = assertion.DeepEquals.Syntax;
        var actual = Written(assertion.Actual).Expression;
        var expected = Written(assertion.Expected).Expression;
        var expectedNode = expected;
        Edit(deepEquals, current =>
        {
            // The edits are made in the order of the text, so this one is before the one of the argument list.
            expectedNode = AsJson(assertion.Expected, current);
            return AsJson(assertion.Actual, current).WithTriviaFrom(current);
        });
        Edit(call.ArgumentList, list => list.AddArguments(SyntaxFactory.Argument(expectedNode)));
        _changesValue = true;
        return (actual.SpanStart < expected.SpanStart || (IsRead(assertion.Actual) && IsRead(assertion.Expected)))
            && !HasCommentOutside(deepEquals, actual.Span, expected.Span)
            && !HasCommentOutside(call.ArgumentList);
    }

    /// <summary>Whether an argument is a literal or only reads a variable or a field of the test, so it gives the same value
    /// before and after another one that does.</summary>
    /// <param name="argument">The argument.</param>
    /// <returns>Whether it does.</returns>
    private static bool IsRead(IArgumentOperation argument)
        => JsonSymbols.Written(argument.Value) is ILiteralOperation or ILocalReferenceOperation or IParameterReferenceOperation
            or IFieldReferenceOperation { Instance: null or IInstanceReferenceOperation };

    /// <summary>Gets an argument as it is written. Its operation knows only the value, which leaves out the <c>!</c> or the
    /// parentheses around it.</summary>
    /// <param name="argument">The argument.</param>
    /// <returns>The syntax.</returns>
    private static ArgumentSyntax Written(IArgumentOperation argument) => argument.Syntax.FirstAncestorOrSelf<ArgumentSyntax>()!;

    /// <summary>Gets an argument of <c>DeepEquals</c> as a value that the assertion takes as the same JSON. A
    /// <see langword="string"/> is a JSON string for <c>DeepEquals</c> and the text of a document for the assertion, so it
    /// gets a cast to <c>JsonNode</c>.</summary>
    /// <param name="argument">The argument.</param>
    /// <param name="current">The call of <c>DeepEquals</c> with the edits inside it made.</param>
    /// <returns>The expression, without the trivia around it.</returns>
    private ExpressionSyntax AsJson(IArgumentOperation argument, SyntaxNode current)
    {
        var written = Written(argument);
        var position = written.FirstAncestorOrSelf<ArgumentListSyntax>()!.Arguments.IndexOf(written);
        var expression = Typed<ArgumentListSyntax>(current).Arguments[position].Expression.WithoutTrivia();
        if (!SymbolEqualityComparer.Default.Equals(JsonSymbols.Written(argument.Value).Type, model.Compilation.GetSpecialType(SpecialType.System_String)))
        {
            return expression;
        }

        var node = SyntaxFactory.ParseTypeName(CanBeNull(written.Expression) ? NodeType + "?" : NodeType);
        return SyntaxFactory.CastExpression(
            node.WithAdditionalAnnotations(Simplifier.Annotation),
            SyntaxFactory.ParenthesizedExpression(expression).WithAdditionalAnnotations(Simplifier.Annotation));
    }

    /// <summary>Whether the compiler warns about reading a member of a value, because it can be
    /// <see langword="null"/>.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether it does.</returns>
    private bool CanBeNull(ExpressionSyntax value)
        => model.GetTypeInfo(value, cancellationToken).Nullability.FlowState is NullableFlowState.MaybeNull;

    /// <summary>Whether the assertion compiles with these edits, together with what is called on it and what its result is
    /// used for, and the next assertion in the chain is still about the same value.</summary>
    /// <param name="call">The call to rewrite.</param>
    /// <returns>Whether it does.</returns>
    private bool Compiles(InvocationExpressionSyntax call)
    {
        var chain = AssertionChain.Whole(call);
        var rewritten = chain.ReplaceNodes(Nodes, Replace);
        if ((_changesValue && AssertionChain.NamesAfter(call).Any(AssertionChain.IsNextAssertion))
            || model.GetSpeculativeSymbolInfo(chain.SpanStart, rewritten, SpeculativeBindingOption.BindAsExpression).Symbol is null)
        {
            return false;
        }

        var result = chain.Parent as AwaitExpressionSyntax ?? chain;
        return IsUnused(result)
            || (CallWithLambda(result) is { } outer ? Compiles(outer) : IsConvertible(result));
    }

    /// <summary>Gets the call that takes the lambda an expression is the result of, as in
    /// <c>Satisfy(item => item.IsEqualTo(node))</c>. The type of the lambda can decide what that call returns.</summary>
    /// <param name="result">The expression.</param>
    /// <returns>The call, or <see langword="null"/> for an expression that is no such result.</returns>
    private static InvocationExpressionSyntax? CallWithLambda(ExpressionSyntax result)
        => result.Parent is LambdaExpressionSyntax { Parent: ArgumentSyntax { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax call } } } ? call : null;

    /// <summary>Whether an expression still has a type that its place takes with these edits. An awaited assertion gives the
    /// asserted value, so that has to stay the same one.</summary>
    /// <param name="result">The expression.</param>
    /// <returns>Whether it does.</returns>
    private bool IsConvertible(ExpressionSyntax result)
        => !(_changesValue && result is AwaitExpressionSyntax)
            && model.Compilation.HasImplicitConversion(
                model.GetSpeculativeTypeInfo(result.SpanStart, result.ReplaceNodes(Nodes, Replace), SpeculativeBindingOption.BindAsExpression).Type,
                model.GetTypeInfo(result, cancellationToken).ConvertedType);

    /// <summary>Whether nothing uses the value of an expression: it is a statement, or the whole body of a method or lambda
    /// that returns no value.</summary>
    /// <param name="result">The expression.</param>
    /// <returns>Whether it is unused.</returns>
    private bool IsUnused(ExpressionSyntax result)
        => model.GetOperation(result, cancellationToken)?.Parent is IExpressionStatementOperation;

    /// <summary>Gets the arguments of <c>IsEquivalentJsonTo</c>. What follows the last argument, such as the line break before
    /// a parenthesis on its own line, follows the new last one.</summary>
    /// <param name="list">The arguments of the call to rewrite.</param>
    /// <param name="position">The position of the expected value.</param>
    /// <param name="isDocument">Whether the expected value is a <c>JsonDocument</c>.</param>
    /// <param name="ignoresArrayOrder">Whether array items may be in any order.</param>
    /// <returns>The arguments.</returns>
    private static ArgumentListSyntax Arguments(ArgumentListSyntax list, int position, bool isDocument, bool ignoresArrayOrder)
    {
        var last = list.Arguments.Last();
        var expected = list.Arguments[position];
        expected = expected == last ? expected.WithoutTrailingTrivia() : expected;
        if (isDocument)
        {
            expected = expected.WithExpression(RootElement(expected.Expression));
        }

        var arguments = SyntaxFactory.SingletonSeparatedList(expected);
        if (ignoresArrayOrder)
        {
            arguments = arguments.Add(SyntaxFactory.Argument(SyntaxFactory.ParseExpression("static options => options.IgnoreArrayOrder()")
                .WithLeadingTrivia(SyntaxFactory.Space)));
        }

        var end = arguments.Last();
        return list.WithArguments(arguments.Replace(end, end.WithTrailingTrivia(end.GetTrailingTrivia().AddRange(last.GetTrailingTrivia()))));
    }

    /// <summary>Gets the root element of a <c>JsonDocument</c>.</summary>
    /// <param name="document">The document. It is put between parentheses, which the workspace removes where they are not
    /// needed.</param>
    /// <returns>The expression, with the trivia around <paramref name="document"/>.</returns>
    private static ExpressionSyntax RootElement(ExpressionSyntax document)
        => SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                SyntaxFactory.ParenthesizedExpression(document.WithoutTrivia()).WithAdditionalAnnotations(Simplifier.Annotation),
                SyntaxFactory.IdentifierName("RootElement"))
            .WithTriviaFrom(document);

    /// <summary>Whether a node holds a comment or a directive outside the parts of it that are kept.</summary>
    /// <param name="node">The node.</param>
    /// <param name="kept">The parts that are kept.</param>
    /// <returns>Whether it does.</returns>
    private static bool HasCommentOutside(SyntaxNode node, params TextSpan[] kept)
        => node.DescendantTrivia().Any(trivia => !trivia.IsKind(SyntaxKind.WhitespaceTrivia)
            && !trivia.IsKind(SyntaxKind.EndOfLineTrivia)
            && !kept.Any(part => part.Contains(trivia.Span)));
}
