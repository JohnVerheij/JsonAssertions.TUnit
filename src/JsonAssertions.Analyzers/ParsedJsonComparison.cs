using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace JsonAssertions.Analyzers;

/// <summary>A call of TUnit's <c>IsEqualTo</c> or <c>IsEquivalentTo</c> with parsed JSON on both sides
/// (<c>JSONA001</c>).</summary>
internal sealed class ParsedJsonComparison
{
    /// <summary>The assertions the rule is about.</summary>
    private static readonly ImmutableHashSet<string> Names = ImmutableHashSet.Create(StringComparer.Ordinal, "IsEqualTo", "IsEquivalentTo");

    /// <summary>Creates a comparison.</summary>
    /// <param name="expected">The argument with the expected JSON.</param>
    /// <param name="ignoresArrayOrder">Whether the items of the array may be in any order.</param>
    private ParsedJsonComparison(IArgumentOperation expected, bool ignoresArrayOrder)
    {
        Expected = expected;
        IgnoresArrayOrder = ignoresArrayOrder;
    }

    /// <summary>Gets the argument with the expected JSON.</summary>
    public IArgumentOperation Expected { get; }

    /// <summary>Gets whether the items of the array may be in any order: <c>IsEquivalentTo</c> on a <c>JsonArray</c> without
    /// <c>CollectionOrdering.Matching</c>.</summary>
    public bool IgnoresArrayOrder { get; }

    /// <summary>Reads a call.</summary>
    /// <param name="call">The call.</param>
    /// <param name="symbols">The JSON types.</param>
    /// <returns>The comparison, or <see langword="null"/> when the call is another one, or one that
    /// <c>IsEquivalentJsonTo</c> cannot replace: with a comparer, or in the order of an object's properties.</returns>
    public static ParsedJsonComparison? Read(IInvocationOperation call, JsonSymbols symbols)
        => Names.Contains(call.TargetMethod.Name)
            && JsonSymbols.IsTUnitAssertion(call.TargetMethod)
            && symbols.AssertedTypes(call.TargetMethod).FirstOrDefault(type => IsJson(type, symbols)) is { } asserted
                ? Read(call, asserted, symbols)
                : null;

    /// <summary>Reads a call of one of the assertions on a JSON value.</summary>
    /// <param name="call">The call.</param>
    /// <param name="asserted">The type of the asserted value.</param>
    /// <param name="symbols">The JSON types.</param>
    /// <returns>The comparison, or <see langword="null"/> when <c>IsEquivalentJsonTo</c> cannot replace the call.</returns>
    private static ParsedJsonComparison? Read(IInvocationOperation call, ITypeSymbol asserted, JsonSymbols symbols)
    {
        var expected = JsonSymbols.Argument(call, 1);
        var value = JsonSymbols.Written(expected.Value);
        return !symbols.IsParsedJson(value.Type)
            || JsonSymbols.IsNullOrDefault(value)
            || IsComparedOtherwise(call)
            || IsObjectInOrder(call, asserted, symbols)
                ? null
                : new ParsedJsonComparison(expected, IsInOrder(call) is false && symbols.IsArray(asserted));
    }

    /// <summary>Whether the properties of a JSON object are compared in their order, which <c>IsEquivalentJsonTo</c> does not
    /// look at.</summary>
    /// <param name="call">The call.</param>
    /// <param name="asserted">The type of the asserted value.</param>
    /// <param name="symbols">The JSON types.</param>
    /// <returns>Whether they are.</returns>
    private static bool IsObjectInOrder(IInvocationOperation call, ITypeSymbol asserted, JsonSymbols symbols)
        => IsInOrder(call) is true && symbols.IsObject(asserted);

    /// <summary>Whether the asserted value is parsed JSON, or the list that <c>Assert.That</c> takes a <c>JsonObject</c> or a
    /// <c>JsonArray</c> as.</summary>
    /// <param name="asserted">The type of the asserted value.</param>
    /// <param name="symbols">The JSON types.</param>
    /// <returns>Whether it is.</returns>
    private static bool IsJson(ITypeSymbol asserted, JsonSymbols symbols)
        => symbols.IsParsedJson(asserted) || symbols.IsArray(asserted) || symbols.IsObject(asserted);

    /// <summary>Whether the test says how to compare: with an argument after the expected value that is not a constant
    /// ordering, such as a comparer, or with <c>Using(...)</c> on the assertion.</summary>
    /// <param name="call">The call.</param>
    /// <returns>Whether it does.</returns>
    private static bool IsComparedOtherwise(IInvocationOperation call)
        => call.Arguments.Any(static argument => argument.ArgumentKind is ArgumentKind.Explicit
                && argument.Parameter!.Ordinal > 1
                && !(IsOrdering(argument) && argument.Value.ConstantValue.HasValue))
            || IsFollowedByUsing(call.Syntax);

    /// <summary>Whether <c>Using(...)</c> is called on the assertion that a call returns, directly or after other options of
    /// it.</summary>
    /// <param name="call">The call.</param>
    /// <returns>Whether it is.</returns>
    private static bool IsFollowedByUsing(SyntaxNode call)
    {
        while (call.Parent is MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax next } member)
        {
            if (string.Equals(member.Name.Identifier.ValueText, "Using", StringComparison.Ordinal))
            {
                return true;
            }

            call = next;
        }

        return false;
    }

    /// <summary>Whether an argument is the ordering of a collection comparison.</summary>
    /// <param name="argument">The argument.</param>
    /// <returns>Whether it is.</returns>
    private static bool IsOrdering(IArgumentOperation argument) => string.Equals(argument.Parameter!.Type.Name, "CollectionOrdering", StringComparison.Ordinal);

    /// <summary>Whether a collection comparison is in order: its ordering, a constant, is
    /// <c>CollectionOrdering.Matching</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>Whether it is, or <see langword="null"/> for a comparison without an ordering.</returns>
    private static bool? IsInOrder(IInvocationOperation call)
        => call.Arguments.FirstOrDefault(IsOrdering) is { } ordering
            ? ordering.Parameter!.Type.GetMembers("Matching").OfType<IFieldSymbol>()
                .Any(matching => Equals(matching.ConstantValue, ordering.Value.ConstantValue.Value))
            : null;
}
