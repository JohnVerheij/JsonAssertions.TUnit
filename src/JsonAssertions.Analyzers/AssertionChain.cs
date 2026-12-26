using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace JsonAssertions.Analyzers;

/// <summary>What a test reads and calls on the result of a call, such as <c>.Because("...")</c> or
/// <c>.And.IsNotNull()</c>.</summary>
internal static class AssertionChain
{
    /// <summary>Gets a call together with the members that are read and called on its result. Parentheses, a cast, a
    /// <c>!</c> and a <c>?.</c> between them change nothing.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The whole expression.</returns>
    public static ExpressionSyntax Whole(SyntaxNode call) => Parts(call).Last();

    /// <summary>Gets the names of the members that are read and called on the result of a call, in their order.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The names.</returns>
    public static IEnumerable<string> NamesAfter(SyntaxNode call) => MembersAfter(call).Select(static name => name.Identifier.ValueText);

    /// <summary>Gets the members that are used on a call, such as <c>Because</c> and <c>And</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>Their names in the code.</returns>
    public static IEnumerable<SimpleNameSyntax> MembersAfter(SyntaxNode call)
        => Whole(call)
            .DescendantNodes(static node => node is not (ArgumentListSyntax or TypeArgumentListSyntax))
            .OfType<SimpleNameSyntax>()
            .Where(name => name.SpanStart >= call.Span.End);

    /// <summary>Gets the members that are used on a call before the next assertion: up to the first <c>And</c> or <c>Or</c>,
    /// and that one too.</summary>
    /// <param name="call">The call.</param>
    /// <returns>Their names in the code.</returns>
    public static IEnumerable<SimpleNameSyntax> UpToNextAssertion(SyntaxNode call)
    {
        var members = MembersAfter(call).ToList();
        var next = members.FindIndex(static name => IsNextAssertion(name.Identifier.ValueText));
        return next < 0 ? members : members.Take(next + 1);
    }

    /// <summary>Whether a member starts the next assertion on the same value.</summary>
    /// <param name="name">The name of the member.</param>
    /// <returns>Whether it does.</returns>
    public static bool IsNextAssertion(string name)
        => string.Equals(name, "And", StringComparison.Ordinal) || string.Equals(name, "Or", StringComparison.Ordinal);

    /// <summary>Gets a call and the expressions around it, up to the whole chain.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The expressions, from the inside out.</returns>
    private static IEnumerable<ExpressionSyntax> Parts(SyntaxNode call)
        => call.AncestorsAndSelf()
            .TakeWhile(static node => node is InvocationExpressionSyntax
                or MemberAccessExpressionSyntax
                or ConditionalAccessExpressionSyntax
                or ParenthesizedExpressionSyntax
                or CastExpressionSyntax
                or PostfixUnaryExpressionSyntax)
            .OfType<ExpressionSyntax>();
}
