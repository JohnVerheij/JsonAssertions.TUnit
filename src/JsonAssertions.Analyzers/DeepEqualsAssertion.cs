using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace JsonAssertions.Analyzers;

/// <summary><c>Assert.That(JsonNode.DeepEquals(a, b)).IsTrue()</c>, or the same with <c>JsonElement.DeepEquals</c>
/// (<c>JSONA002</c>).</summary>
internal sealed class DeepEqualsAssertion
{
    /// <summary>Creates an assertion.</summary>
    /// <param name="deepEquals">The call of <c>DeepEquals</c>.</param>
    private DeepEqualsAssertion(IInvocationOperation deepEquals)
    {
        DeepEquals = deepEquals;
        Actual = JsonSymbols.Argument(deepEquals, 0);
        Expected = JsonSymbols.Argument(deepEquals, 1);
    }

    /// <summary>Gets the call of <c>DeepEquals</c>.</summary>
    public IInvocationOperation DeepEquals { get; }

    /// <summary>Gets the first of the two JSON values.</summary>
    public IArgumentOperation Actual { get; }

    /// <summary>Gets the second of the two JSON values.</summary>
    public IArgumentOperation Expected { get; }

    /// <summary>Reads a call.</summary>
    /// <param name="call">The call.</param>
    /// <param name="symbols">The JSON types.</param>
    /// <returns>The assertion, or <see langword="null"/> when the call is another one, or when it asserts that a value is
    /// <see langword="null"/>.</returns>
    public static DeepEqualsAssertion? Read(IInvocationOperation call, JsonSymbols symbols)
    {
        if (ValueThatIsTrue(call, symbols) is not IInvocationOperation deepEquals
            || !string.Equals(deepEquals.TargetMethod.Name, "DeepEquals", StringComparison.Ordinal)
            || !symbols.DeclaresDeepEquals(deepEquals.TargetMethod.ContainingType))
        {
            return null;
        }

        var assertion = new DeepEqualsAssertion(deepEquals);
        return JsonSymbols.IsNullOrDefault(JsonSymbols.Written(assertion.Actual.Value))
            || JsonSymbols.IsNullOrDefault(JsonSymbols.Written(assertion.Expected.Value))
                ? null
                : assertion;
    }

    /// <summary>Gets the value in <c>Assert.That(value).IsTrue()</c>.</summary>
    /// <param name="call">The call.</param>
    /// <param name="symbols">The JSON types.</param>
    /// <returns>The value as it is written, or <see langword="null"/> when the call is another one.</returns>
    private static IOperation? ValueThatIsTrue(IInvocationOperation call, JsonSymbols symbols)
        => string.Equals(call.TargetMethod.Name, "IsTrue", StringComparison.Ordinal)
            && JsonSymbols.IsTUnitAssertion(call.TargetMethod)
            && JsonSymbols.Written(JsonSymbols.Argument(call, 0).Value) is IInvocationOperation that
            && symbols.IsAssertThat(that)
                ? JsonSymbols.Written(JsonSymbols.Argument(that, 0).Value)
                : null;
}
