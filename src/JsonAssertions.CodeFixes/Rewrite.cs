using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using JsonAssertions.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Simplification;
using Microsoft.CodeAnalysis.Text;

namespace JsonAssertions.CodeFixes;

/// <summary>Turns a reported comparison into a call of <c>IsEquivalentJsonTo</c>, when the rest of the test keeps its
/// meaning.</summary>
/// <param name="model">The document's semantic model.</param>
/// <param name="symbols">The JSON types.</param>
/// <param name="cancellationToken">The fix's token.</param>
internal sealed class Rewrite(SemanticModel model, JsonSymbols symbols, CancellationToken cancellationToken)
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

    /// <summary>The assertion with <c>DeepEquals</c> that the new call replaces, if it does. That one compares the values where
    /// it is called, the new one where it is awaited.</summary>
    private DeepEqualsAssertion? _deepEquals;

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
    internal static TNode Typed<TNode>(SyntaxNode node)
        where TNode : SyntaxNode
        => node.DescendantNodesAndSelf().OfType<TNode>().First();

    /// <summary>Gets the call that a diagnostic is on.</summary>
    /// <param name="root">The root of the document's tree.</param>
    /// <param name="diagnostic">The diagnostic.</param>
    /// <returns>The call.</returns>
    public static InvocationExpressionSyntax Call(SyntaxNode root, Diagnostic diagnostic)
        => root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true).FirstAncestorOrSelf<InvocationExpressionSyntax>()!;

    /// <summary>Rewrites a reported call.</summary>
    /// <param name="model">The document's semantic model.</param>
    /// <param name="call">The call.</param>
    /// <param name="cancellationToken">The fix's token.</param>
    /// <returns>The document with the new call, or <see langword="null"/> when a comment or directive would be lost, when a
    /// <c>JsonDocument</c> can be <see langword="null"/>, when the compiler would report an error or a warning that it does
    /// not report now, such as for an assertion on a <c>JsonDocument</c> that a delegate gives, or when the code around the
    /// call would mean something else.</returns>
    public static async Task<SemanticModel?> CreateAsync(SemanticModel model, InvocationExpressionSyntax call, CancellationToken cancellationToken)
    {
        if (call.Expression is not MemberAccessExpressionSyntax member || HasCommentOutside(member.Name))
        {
            return null;
        }

        var symbols = JsonSymbols.Create(model.Compilation)!;
        var operation = Enumerable.Repeat(model.GetOperation(call, cancellationToken), 1).OfType<IInvocationOperation>().Single();
        var rewrite = new Rewrite(model, symbols, cancellationToken);
        rewrite.Edit(member.Name, static name => SyntaxFactory.IdentifierName(AssertionName).WithTriviaFrom(name));
        if (!rewrite.AddEdits(call, operation))
        {
            return null;
        }

        var code = await EditedCode.CreateAsync(model, call, rewrite._edits, cancellationToken).ConfigureAwait(false);
        return rewrite.IsTheAssertion(code.After(call)) && rewrite.KeepsTheMeaning(call, code) ? code.Model : null;
    }

    /// <summary>Adds the edits for the arguments of a reported call.</summary>
    /// <param name="call">The call.</param>
    /// <param name="operation">The call as an operation.</param>
    /// <returns>Whether the new call keeps what the test says.</returns>
    private bool AddEdits(InvocationExpressionSyntax call, IInvocationOperation operation)
    {
        if (ParsedJsonComparison.Read(operation, symbols) is { } comparison)
        {
            return AddComparison(call, operation, comparison);
        }

        _deepEquals = DeepEqualsAssertion.Read(operation, symbols)!;
        return AddDeepEquals(call, _deepEquals);
    }

    /// <summary>Adds the edits for <c>IsEqualTo</c> or <c>IsEquivalentTo</c>: only the expected value stays an argument, and
    /// a <c>JsonDocument</c> on either side becomes its root element.</summary>
    /// <param name="call">The call.</param>
    /// <param name="operation">The call as an operation.</param>
    /// <param name="comparison">What the call compares.</param>
    /// <returns>Whether every comment and directive is kept, and no document can be <see langword="null"/>.</returns>
    private bool AddComparison(InvocationExpressionSyntax call, IInvocationOperation operation, ParsedJsonComparison comparison)
    {
        var expected = Written(comparison.Expected);
        var position = call.ArgumentList.Arguments.IndexOf(expected);
        var isDocument = symbols.IsDocument(JsonSymbols.Written(comparison.Expected.Value).Type);
        var canRead = !isDocument || HasRoot(comparison.Expected);
        Edit(call.ArgumentList, list => Arguments(list, position, isDocument, comparison.IgnoresArrayOrder));
        if (JsonSymbols.Written(JsonSymbols.Argument(operation, 0).Value) is IInvocationOperation that
            && symbols.IsAssertThat(that)
            && JsonSymbols.Argument(that, 0) is var asserted
            && symbols.IsDocument(JsonSymbols.Written(asserted.Value).Type))
        {
            canRead &= HasRoot(asserted);
            _changesValue = true;
            Edit(Written(asserted).Expression, RootElement);
        }

        return canRead && !HasCommentOutside(call.ArgumentList, expected.FullSpan);
    }

    /// <summary>Whether a new call is one of this package's <c>IsEquivalentJsonTo</c>, and not of another assertion with that
    /// name, such as one of the test: that one can compare something else. In place of <c>DeepEquals</c> it also takes the
    /// expected value as that one does: the assertion has an overload for the text of a document, which a value that converts
    /// to a <see langword="string"/> as well would go to.</summary>
    /// <param name="method">The method of the new call, or <see langword="null"/> when it does not compile.</param>
    /// <returns>Whether it is.</returns>
    private bool IsTheAssertion(ISymbol? method)
        => method is IMethodSymbol assertion
            && symbols.IsOfThisPackage(assertion)
            && (_deepEquals is null
                || SymbolEqualityComparer.Default.Equals(assertion.Parameters[0].Type, _deepEquals.Expected.Parameter!.Type));

    /// <summary>Adds the edits for <c>IsTrue()</c> after <c>DeepEquals</c>: the assertion is on the first of the two values,
    /// and the second is its argument.</summary>
    /// <param name="call">The call of <c>IsTrue</c>.</param>
    /// <param name="assertion">The assertion.</param>
    /// <returns>Whether every comment and directive is kept, the values are still read in the order of the test (named
    /// arguments can have the second one first), and the same two are compared: a date in the call has another JSON text than
    /// the same moment can have in the other document.</returns>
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
        return actual.SpanStart < expected.SpanStart
            && !HasCommentOutside(deepEquals, actual.Span, expected.Span)
            && !HasCommentOutside(call.ArgumentList)
            && !assertion.DeepEquals.Descendants().Any(symbols.IsJsonOfAMoment)
            && KeepsTheValues(call, deepEquals.Span.End);
    }

    /// <summary>Whether nothing after <c>DeepEquals</c> can change one of the values before the assertion is awaited: no
    /// argument and no member that is code of the test.</summary>
    /// <param name="call">The call of <c>IsTrue</c>.</param>
    /// <param name="end">The end of the call of <c>DeepEquals</c>.</param>
    /// <returns>Whether that is so.</returns>
    private bool KeepsTheValues(InvocationExpressionSyntax call, int end)
        => AssertionChain.Whole(call).DescendantNodes(node => !(node is ArgumentSyntax && node.SpanStart >= end)).OfType<ArgumentSyntax>()
                .Where(argument => argument.SpanStart >= end)
                .All(argument => model.GetOperation(argument, cancellationToken) is IArgumentOperation { Value: var value } && HasNoEffect(value))
            && AssertionChain.MembersAfter(call).All(member => symbols.IsLibraryCode(model.GetSymbolInfo(member, cancellationToken).Symbol));

    /// <summary>Whether getting a value runs no code of the test: a constant, a local, a parameter, or a text made of
    /// them.</summary>
    /// <param name="value">The value as the call gets it, so with its conversion to the type of the parameter: that one can
    /// be code of the test.</param>
    /// <returns>Whether it does not.</returns>
    private static bool HasNoEffect(IOperation? value)
        => value is { ConstantValue.HasValue: true } or ILocalReferenceOperation or IParameterReferenceOperation
            || (value is IInterpolatedStringOperation text
                && text.Parts.OfType<IInterpolationOperation>().All(static part => HasNoEffect(part.Expression) && HasOwnText(part.Expression)));

    /// <summary>Whether the text of a value comes from .NET itself: a <see langword="string"/>, a number, a
    /// <see langword="char"/> or a <see langword="bool"/>. The <c>ToString()</c> of another type is code that can do
    /// anything.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether it does.</returns>
    private static bool HasOwnText(IOperation value)
        => value.Type!.SpecialType is >= SpecialType.System_Boolean and <= SpecialType.System_String;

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

    /// <summary>Whether a <c>JsonDocument</c> is there to read the root element of. In code without nullable annotations the
    /// compiler does not know, and a <c>?.</c> says that it can be missing.</summary>
    /// <param name="document">The argument with the document.</param>
    /// <returns>Whether it is.</returns>
    private bool HasRoot(IArgumentOperation document)
        => model.GetTypeInfo(Written(document).Expression, cancellationToken).Nullability.FlowState switch
        {
            NullableFlowState.NotNull => true,
            NullableFlowState.MaybeNull => false,
            _ => JsonSymbols.Written(document.Value) is not IConditionalAccessOperation,
        };

    /// <summary>Whether the code around the call keeps its meaning with the new assertion, and the compiler takes all of
    /// it.</summary>
    /// <param name="call">The call to rewrite.</param>
    /// <param name="code">The document with the new call.</param>
    /// <returns>Whether it does. Next to a call that does not compile it does not: nothing says what that one means.</returns>
    private bool KeepsTheMeaning(InvocationExpressionSyntax call, EditedCode code)
    {
        SyntaxNode[] assertion = [.. AssertionChain.UpToNextAssertion(call)];
        return call.Ancestors().OfType<InvocationExpressionSyntax>().All(outer => code.Before(outer) is not null)
            && code.Members.All(member => code.IsTheSame(member) || (assertion.Contains(member) && IsLibraryCode(member, code)))
            && code.Items.All(code.GoesToTheSameAdd)
            && code.AddsNoDiagnostic()
            && CanBeUsed(call, code);
    }

    /// <summary>Whether a member of the assertion, such as <c>Because</c>, is TUnit's or .NET's own, before and after: the new
    /// assertion can have one of its own that does the same.</summary>
    /// <param name="member">The member.</param>
    /// <param name="code">The document with the new call.</param>
    /// <returns>Whether it is.</returns>
    private bool IsLibraryCode(SyntaxNode member, EditedCode code)
        => symbols.IsLibraryCode(code.Before(member)) && symbols.IsLibraryCode(code.After(member));

    /// <summary>Whether what comes after a call, and the place of the whole expression, can use another result.</summary>
    /// <param name="call">The call.</param>
    /// <param name="code">The document with the new call.</param>
    /// <returns>Whether they can: also when nothing uses it.</returns>
    private bool CanBeUsed(InvocationExpressionSyntax call, EditedCode code)
    {
        var chain = AssertionChain.Whole(call);
        var result = chain.Parent as AwaitExpressionSyntax ?? chain;
        return !(_changesValue && AssertionChain.NamesAfter(call).Any(AssertionChain.IsNextAssertion))
            && (IsUnused(result) || CanBeRead(result, code));
    }

    /// <summary>Whether what reads the result of an expression can read another one: not an assertion on values that the test
    /// can still change before it runs, and not another value.</summary>
    /// <param name="result">The expression.</param>
    /// <param name="code">The document with the new call.</param>
    /// <returns>Whether it can.</returns>
    private bool CanBeRead(ExpressionSyntax result, EditedCode code)
    {
        if (_deepEquals is not null && IsKept(result))
        {
            return false;
        }

        return CallWithLambda(result) is { } outer
            ? CanBeUsed(outer, code) && TakesTheNewValue(outer, result, code)
            : !(_changesValue && result is AwaitExpressionSyntax) && code.HasTheSameUse(result);
    }

    /// <summary>Whether a call that takes a lambda does the same when the value of the lambda is another one, as nothing reads
    /// it. A method of TUnit or .NET with a type parameter for it, such as <c>Assert.That</c> or <c>Task.Run</c>, only hands it
    /// on, and the checks on an exception do not look at it. A method of the test, or one that takes an
    /// <see langword="object"/> or a <c>JsonNode</c>, can do anything with it.</summary>
    /// <param name="call">The call.</param>
    /// <param name="value">The result of the lambda.</param>
    /// <param name="code">The document with the new call.</param>
    /// <returns>Whether it does.</returns>
    private bool TakesTheNewValue(InvocationExpressionSyntax call, ExpressionSyntax value, EditedCode code)
        => !_changesValue
            || ((value is not AwaitExpressionSyntax || !code.HasTheSameTypes(call))
                && AssertionChain.NamesAfter(call).Take(1).All(static name => name.StartsWith("Throws", StringComparison.Ordinal))
                && symbols.IsLibraryCode(code.Before(call)));

    /// <summary>Whether an expression is an assertion that has not run yet, so that the test can change the values before it
    /// does. A <c>Task</c>, as <c>AssertAsync()</c> returns, has compared them.</summary>
    /// <param name="result">The expression.</param>
    /// <returns>Whether it is.</returns>
    private bool IsKept(ExpressionSyntax result)
        => result is not AwaitExpressionSyntax
            && !model.Compilation.HasImplicitConversion(
                model.GetTypeInfo(result, cancellationToken).Type,
                model.Compilation.GetTypeByMetadataName("System.Threading.Tasks.Task"));

    /// <summary>Gets the call that takes the lambda an expression is the result of, as in
    /// <c>Satisfy(item => item.IsEqualTo(node))</c>. The type of the lambda can decide what that call returns.</summary>
    /// <param name="result">The expression.</param>
    /// <returns>The call, or <see langword="null"/> for an expression that is no such result.</returns>
    private static InvocationExpressionSyntax? CallWithLambda(ExpressionSyntax result)
        => result.Parent is LambdaExpressionSyntax { Parent: ArgumentSyntax { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax call } } } ? call : null;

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

    /// <summary>Whether a node holds a comment or a directive outside the parts of it that are kept. One before or after the
    /// node stays where it is.</summary>
    /// <param name="node">The node.</param>
    /// <param name="kept">The parts that are kept.</param>
    /// <returns>Whether it does.</returns>
    private static bool HasCommentOutside(SyntaxNode node, params TextSpan[] kept)
        => node.DescendantTrivia(node.Span).Any(trivia => !trivia.IsKind(SyntaxKind.WhitespaceTrivia)
            && !trivia.IsKind(SyntaxKind.EndOfLineTrivia)
            && node.Span.Contains(trivia.Span)
            && !kept.Any(part => part.Contains(trivia.Span)));
}
