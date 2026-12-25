using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using JsonAssertions;
using TUnit.Assertions.Attributes;
using TUnit.Assertions.Core;

namespace JsonAssertions.TUnit;

/// <summary>
/// Fluent TUnit entry points for asserting that a JSON document is structurally equivalent to an
/// expected one. Equivalence is independent of object-property order and of the lexical form of
/// numbers (<c>1</c>, <c>1.0</c>, and <c>1e0</c> are equal); arrays are position-sensitive unless
/// <see cref="JsonEquivalenceOptions.IgnoreArrayOrder"/> is enabled through the configure callback,
/// and any path registered with <see cref="JsonEquivalenceOptions.IgnorePath"/> is excluded. Each
/// method is generated into a TUnit assertion chain via the <c>[GenerateAssertion]</c> source
/// generator and delegates to <see cref="JsonEquivalence"/> in the framework-agnostic core. Both a
/// JSON <see cref="string"/> and a <see cref="JsonElement"/> are accepted as the asserted value; the
/// expected document is supplied as a JSON <see cref="string"/>. The forms on a <see cref="JsonNode"/> and
/// those with a parsed expected document are extensions of <c>Assert.That(...)</c> only.
/// </summary>
public static class JsonEquivalenceAssertions
{
    /// <summary>Asserts that the JSON string is structurally equivalent to <paramref name="expected"/>.</summary>
    /// <param name="actual">The actual JSON document text.</param>
    /// <param name="expected">The expected JSON document text.</param>
    [GenerateAssertion(ExpectationMessage = Expectations.IsEquivalentJsonTo)]
    public static AssertionResult IsEquivalentJsonTo(this string actual, string expected)
        => IsEquivalentJsonTo(actual, expected, configure: null);

    /// <summary>Asserts that the JSON string is structurally equivalent to <paramref name="expected"/>,
    /// with comparison options (ignored paths, order-insensitive arrays) set by
    /// <paramref name="configure"/>.</summary>
    /// <param name="actual">The actual JSON document text.</param>
    /// <param name="expected">The expected JSON document text.</param>
    /// <param name="configure">A callback that sets comparison options. May be
    /// <see langword="null"/> for the defaults.</param>
    [GenerateAssertion(ExpectationMessage = Expectations.IsEquivalentJsonTo)]
    public static AssertionResult IsEquivalentJsonTo(this string actual, string expected, Action<JsonEquivalenceOptions>? configure)
    {
        ArgumentNullException.ThrowIfNull(expected);
        var options = BuildOptions(configure);
        return JsonStringSource.Assert(actual, root => CompareAgainst(root, expected, options));
    }

    /// <summary>Asserts that the JSON element is structurally equivalent to <paramref name="expected"/>.</summary>
    /// <param name="actual">The actual JSON element.</param>
    /// <param name="expected">The expected JSON document text.</param>
    [GenerateAssertion(ExpectationMessage = Expectations.IsEquivalentJsonTo)]
    public static AssertionResult IsEquivalentJsonTo(this JsonElement actual, string expected)
        => IsEquivalentJsonTo(actual, expected, configure: null);

    /// <summary>Asserts that the JSON element is structurally equivalent to <paramref name="expected"/>,
    /// with comparison options (ignored paths, order-insensitive arrays) set by
    /// <paramref name="configure"/>.</summary>
    /// <param name="actual">The actual JSON element.</param>
    /// <param name="expected">The expected JSON document text.</param>
    /// <param name="configure">A callback that sets comparison options. May be
    /// <see langword="null"/> for the defaults.</param>
    [GenerateAssertion(ExpectationMessage = Expectations.IsEquivalentJsonTo)]
    public static AssertionResult IsEquivalentJsonTo(this JsonElement actual, string expected, Action<JsonEquivalenceOptions>? configure)
    {
        ArgumentNullException.ThrowIfNull(expected);
        var options = BuildOptions(configure);
        return JsonElementSource.Assert(actual, root => CompareAgainst(root, expected, options));
    }

    /// <summary>Builds the comparison options, applying the optional configure callback.</summary>
    /// <param name="configure">The optional configurator.</param>
    /// <returns>The built options.</returns>
    internal static JsonEquivalenceOptions BuildOptions(Action<JsonEquivalenceOptions>? configure)
    {
        var options = new JsonEquivalenceOptions();
        configure?.Invoke(options);
        return options;
    }

    /// <summary>Compares a document with an expected JSON text. A text that is not JSON gives a failure that says so.</summary>
    /// <param name="actual">The actual document.</param>
    /// <param name="expected">The expected document text.</param>
    /// <param name="options">The comparison options.</param>
    /// <returns>The assertion result.</returns>
    internal static AssertionResult CompareAgainst(JsonElement actual, string expected, JsonEquivalenceOptions options)
        => CompareAgainst(actual, () => JsonText.Parse(expected), options);

    /// <summary>Compares a document with an expected one that still has to be read. One that has no JSON gives a failure that
    /// says so, with the exception that writing a node threw.</summary>
    /// <param name="actual">The actual document.</param>
    /// <param name="read">Reads the expected document.</param>
    /// <param name="options">The comparison options.</param>
    /// <returns>The assertion result.</returns>
    private static AssertionResult CompareAgainst(JsonElement actual, Func<JsonDocument> read, JsonEquivalenceOptions options)
    {
        JsonDocument expectedDocument;
        try
        {
            expectedDocument = read();
        }
        catch (JsonException exception)
        {
            return AssertionResult.Failed(JsonFailureMessage.ExpectedParseFailure(exception), exception.InnerException);
        }

        using (expectedDocument)
        {
            return CompareAgainst(actual, expectedDocument.RootElement, options);
        }
    }

    /// <summary>Compares a document with an expected node.</summary>
    /// <param name="actual">The actual document.</param>
    /// <param name="expected">The expected node; <see langword="null"/> counts as the JSON value null.</param>
    /// <param name="options">The comparison options.</param>
    /// <returns>The assertion result.</returns>
    internal static AssertionResult CompareAgainst(JsonElement actual, JsonNode? expected, JsonEquivalenceOptions options)
        => CompareAgainst(actual, () => JsonNodeText.Parse(expected), options);

    /// <summary>Compares a document with an expected one. A <see langword="default"/> element gives a failure that says so.</summary>
    /// <param name="actual">The actual document.</param>
    /// <param name="expected">The expected document.</param>
    /// <param name="options">The comparison options.</param>
    /// <returns>The assertion result.</returns>
    internal static AssertionResult CompareAgainst(JsonElement actual, JsonElement expected, JsonEquivalenceOptions options)
    {
        if (expected.ValueKind is JsonValueKind.Undefined)
        {
            return AssertionResult.Failed(JsonFailureMessage.ExpectedDefaultElement);
        }

        return JsonEquivalence.Compare(expected, actual, options) is { } difference
            ? AssertionResult.Failed(JsonFailureMessage.EquivalenceMismatch(difference))
            : AssertionResult.Passed;
    }
}
