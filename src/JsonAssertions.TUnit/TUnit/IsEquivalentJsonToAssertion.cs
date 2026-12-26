using System;
using System.Threading.Tasks;
using TUnit.Assertions.Core;

namespace JsonAssertions.TUnit;

/// <summary>The assertion of the <c>IsEquivalentJsonTo</c> forms on a <see cref="System.Text.Json.Nodes.JsonNode"/> and of
/// those with a parsed expected document.</summary>
/// <typeparam name="TActual">The type of the asserted value.</typeparam>
public sealed class IsEquivalentJsonToAssertion<TActual> : Assertion<TActual>
{
    private readonly Func<TActual?, AssertionResult> _compare;

    /// <summary>Creates the assertion.</summary>
    /// <param name="context">The TUnit assertion context.</param>
    /// <param name="compare">Compares the asserted value with the expected document.</param>
    internal IsEquivalentJsonToAssertion(AssertionContext<TActual> context, Func<TActual?, AssertionResult> compare) : base(context)
    {
        _compare = compare;
    }

    /// <inheritdoc />
    protected override Task<AssertionResult> CheckAsync(EvaluationMetadata<TActual> metadata)
        => Task.FromResult(metadata.Exception is { } exception
            ? AssertionResult.Failed($"threw {exception.GetType().FullName}", exception)
            : _compare(metadata.Value));

    /// <inheritdoc />
    protected override string GetExpectation() => Expectations.IsEquivalentJsonTo;
}
