using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using JsonAssertions;
using JsonAssertions.TUnit;
using TUnit.Assertions.Core;
using Comparison = JsonAssertions.TUnit.JsonEquivalenceAssertions;

namespace TUnit.Assertions.Extensions;

/// <summary>
/// The extensions that TUnit generates for <see cref="Comparison"/>, here joined by the <c>IsEquivalentJsonTo</c> forms
/// that are written by hand: those on a <see cref="JsonNode"/>, a <see cref="JsonObject"/> and a <see cref="JsonArray"/>,
/// and those whose expected document is a <see cref="JsonElement"/> or a <see cref="JsonNode"/>.
/// </summary>
/// <remarks>
/// They are written by hand for two reasons. <c>Assert.That</c> takes a <see cref="JsonObject"/> and a
/// <see cref="JsonArray"/> as a list, and generated forms for the node and the two lists would have the same signature. A
/// generated form also fails on a <see langword="null"/> value before it compares, while a <see langword="null"/> node
/// counts as the JSON value null.
/// </remarks>
public static partial class JsonEquivalenceAssertions
{
    /// <summary>Asserts that the JSON text is structurally equivalent to <paramref name="expected"/>.</summary>
    /// <param name="source">The assertion source.</param>
    /// <param name="expected">The expected JSON element. Its document must not be disposed before the assertion is awaited.</param>
    /// <param name="configure">A callback that sets comparison options: ignored paths, order-insensitive arrays.</param>
    /// <param name="expectedExpression">The caller's expression for <paramref name="expected"/>.</param>
    /// <param name="configureExpression">The caller's expression for <paramref name="configure"/>.</param>
    /// <returns>The assertion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    public static IsEquivalentJsonToAssertion<string> IsEquivalentJsonTo(
        this IAssertionSource<string> source,
        JsonElement expected,
        Action<JsonEquivalenceOptions>? configure = null,
        [CallerArgumentExpression(nameof(expected))] string? expectedExpression = null,
        [CallerArgumentExpression(nameof(configure))] string? configureExpression = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        AppendCall(source, expectedExpression, configureExpression);
        return new IsEquivalentJsonToAssertion<string>(
            source.Context,
            actual => ReadText(actual, root => Comparison.CompareAgainst(root, expected, Comparison.BuildOptions(configure))));
    }

    /// <summary>Asserts that the JSON text is structurally equivalent to <paramref name="expected"/>.</summary>
    /// <param name="source">The assertion source.</param>
    /// <param name="expected">The expected JSON node; <see langword="null"/> counts as the JSON value null.</param>
    /// <param name="configure">A callback that sets comparison options: ignored paths, order-insensitive arrays.</param>
    /// <param name="expectedExpression">The caller's expression for <paramref name="expected"/>.</param>
    /// <param name="configureExpression">The caller's expression for <paramref name="configure"/>.</param>
    /// <returns>The assertion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    public static IsEquivalentJsonToAssertion<string> IsEquivalentJsonTo(
        this IAssertionSource<string> source,
        JsonNode? expected,
        Action<JsonEquivalenceOptions>? configure = null,
        [CallerArgumentExpression(nameof(expected))] string? expectedExpression = null,
        [CallerArgumentExpression(nameof(configure))] string? configureExpression = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        AppendCall(source, expectedExpression, configureExpression);
        return new IsEquivalentJsonToAssertion<string>(
            source.Context,
            actual => ReadText(actual, root => Comparison.CompareAgainst(root, expected, Comparison.BuildOptions(configure))));
    }

    /// <summary>Asserts that the JSON element is structurally equivalent to <paramref name="expected"/>.</summary>
    /// <param name="source">The assertion source.</param>
    /// <param name="expected">The expected JSON element. Its document must not be disposed before the assertion is awaited.</param>
    /// <param name="configure">A callback that sets comparison options: ignored paths, order-insensitive arrays.</param>
    /// <param name="expectedExpression">The caller's expression for <paramref name="expected"/>.</param>
    /// <param name="configureExpression">The caller's expression for <paramref name="configure"/>.</param>
    /// <returns>The assertion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    public static IsEquivalentJsonToAssertion<JsonElement> IsEquivalentJsonTo(
        this IAssertionSource<JsonElement> source,
        JsonElement expected,
        Action<JsonEquivalenceOptions>? configure = null,
        [CallerArgumentExpression(nameof(expected))] string? expectedExpression = null,
        [CallerArgumentExpression(nameof(configure))] string? configureExpression = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        AppendCall(source, expectedExpression, configureExpression);
        return new IsEquivalentJsonToAssertion<JsonElement>(
            source.Context,
            actual => ReadElement(actual, root => Comparison.CompareAgainst(root, expected, Comparison.BuildOptions(configure))));
    }

    /// <summary>Asserts that the JSON element is structurally equivalent to <paramref name="expected"/>.</summary>
    /// <param name="source">The assertion source.</param>
    /// <param name="expected">The expected JSON node; <see langword="null"/> counts as the JSON value null.</param>
    /// <param name="configure">A callback that sets comparison options: ignored paths, order-insensitive arrays.</param>
    /// <param name="expectedExpression">The caller's expression for <paramref name="expected"/>.</param>
    /// <param name="configureExpression">The caller's expression for <paramref name="configure"/>.</param>
    /// <returns>The assertion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    public static IsEquivalentJsonToAssertion<JsonElement> IsEquivalentJsonTo(
        this IAssertionSource<JsonElement> source,
        JsonNode? expected,
        Action<JsonEquivalenceOptions>? configure = null,
        [CallerArgumentExpression(nameof(expected))] string? expectedExpression = null,
        [CallerArgumentExpression(nameof(configure))] string? configureExpression = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        AppendCall(source, expectedExpression, configureExpression);
        return new IsEquivalentJsonToAssertion<JsonElement>(
            source.Context,
            actual => ReadElement(actual, root => Comparison.CompareAgainst(root, expected, Comparison.BuildOptions(configure))));
    }

    /// <summary>Asserts that the JSON node is structurally equivalent to <paramref name="expected"/>.</summary>
    /// <typeparam name="TNode">The type of the node.</typeparam>
    /// <param name="source">The assertion source. A <see langword="null"/> node counts as the JSON value null.</param>
    /// <param name="expected">The expected JSON document text.</param>
    /// <param name="configure">A callback that sets comparison options: ignored paths, order-insensitive arrays.</param>
    /// <param name="expectedExpression">The caller's expression for <paramref name="expected"/>.</param>
    /// <param name="configureExpression">The caller's expression for <paramref name="configure"/>.</param>
    /// <returns>The assertion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="expected"/> is <see langword="null"/>.</exception>
    public static IsEquivalentJsonToAssertion<TNode> IsEquivalentJsonTo<TNode>(
        this IAssertionSource<TNode> source,
        string expected,
        Action<JsonEquivalenceOptions>? configure = null,
        [CallerArgumentExpression(nameof(expected))] string? expectedExpression = null,
        [CallerArgumentExpression(nameof(configure))] string? configureExpression = null)
        where TNode : JsonNode?
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(expected);
        AppendCall(source, expectedExpression, configureExpression);
        return new IsEquivalentJsonToAssertion<TNode>(
            source.Context,
            actual => ReadNode(actual, root => Comparison.CompareAgainst(root, expected, Comparison.BuildOptions(configure))));
    }

    /// <summary>Asserts that the JSON node is structurally equivalent to <paramref name="expected"/>.</summary>
    /// <typeparam name="TNode">The type of the node.</typeparam>
    /// <param name="source">The assertion source. A <see langword="null"/> node counts as the JSON value null.</param>
    /// <param name="expected">The expected JSON element. Its document must not be disposed before the assertion is awaited.</param>
    /// <param name="configure">A callback that sets comparison options: ignored paths, order-insensitive arrays.</param>
    /// <param name="expectedExpression">The caller's expression for <paramref name="expected"/>.</param>
    /// <param name="configureExpression">The caller's expression for <paramref name="configure"/>.</param>
    /// <returns>The assertion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    public static IsEquivalentJsonToAssertion<TNode> IsEquivalentJsonTo<TNode>(
        this IAssertionSource<TNode> source,
        JsonElement expected,
        Action<JsonEquivalenceOptions>? configure = null,
        [CallerArgumentExpression(nameof(expected))] string? expectedExpression = null,
        [CallerArgumentExpression(nameof(configure))] string? configureExpression = null)
        where TNode : JsonNode?
    {
        ArgumentNullException.ThrowIfNull(source);
        AppendCall(source, expectedExpression, configureExpression);
        return new IsEquivalentJsonToAssertion<TNode>(
            source.Context,
            actual => ReadNode(actual, root => Comparison.CompareAgainst(root, expected, Comparison.BuildOptions(configure))));
    }

    /// <summary>Asserts that the JSON node is structurally equivalent to <paramref name="expected"/>.</summary>
    /// <typeparam name="TNode">The type of the node.</typeparam>
    /// <param name="source">The assertion source. A <see langword="null"/> node counts as the JSON value null.</param>
    /// <param name="expected">The expected JSON node; <see langword="null"/> counts as the JSON value null.</param>
    /// <param name="configure">A callback that sets comparison options: ignored paths, order-insensitive arrays.</param>
    /// <param name="expectedExpression">The caller's expression for <paramref name="expected"/>.</param>
    /// <param name="configureExpression">The caller's expression for <paramref name="configure"/>.</param>
    /// <returns>The assertion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    public static IsEquivalentJsonToAssertion<TNode> IsEquivalentJsonTo<TNode>(
        this IAssertionSource<TNode> source,
        JsonNode? expected,
        Action<JsonEquivalenceOptions>? configure = null,
        [CallerArgumentExpression(nameof(expected))] string? expectedExpression = null,
        [CallerArgumentExpression(nameof(configure))] string? configureExpression = null)
        where TNode : JsonNode?
    {
        ArgumentNullException.ThrowIfNull(source);
        AppendCall(source, expectedExpression, configureExpression);
        return new IsEquivalentJsonToAssertion<TNode>(
            source.Context,
            actual => ReadNode(actual, root => Comparison.CompareAgainst(root, expected, Comparison.BuildOptions(configure))));
    }

    /// <summary>Asserts that the <see cref="JsonObject"/> is structurally equivalent to <paramref name="expected"/>.</summary>
    /// <typeparam name="TNode">The type of the values: <see cref="JsonNode"/> or a class derived from it.</typeparam>
    /// <param name="source">The assertion source of a <see cref="JsonObject"/>, which
    /// <c>Assert.That</c> takes as the list of its properties.</param>
    /// <param name="expected">The expected JSON document text.</param>
    /// <param name="configure">A callback that sets comparison options: ignored paths, order-insensitive arrays.</param>
    /// <param name="expectedExpression">The caller's expression for <paramref name="expected"/>.</param>
    /// <param name="configureExpression">The caller's expression for <paramref name="configure"/>.</param>
    /// <returns>The assertion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="expected"/> is <see langword="null"/>.</exception>
    public static IsEquivalentJsonToAssertion<IList<KeyValuePair<string, TNode>>> IsEquivalentJsonTo<TNode>(
        this IAssertionSource<IList<KeyValuePair<string, TNode>>> source,
        string expected,
        Action<JsonEquivalenceOptions>? configure = null,
        [CallerArgumentExpression(nameof(expected))] string? expectedExpression = null,
        [CallerArgumentExpression(nameof(configure))] string? configureExpression = null)
        where TNode : JsonNode?
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(expected);
        AppendCall(source, expectedExpression, configureExpression);
        return new IsEquivalentJsonToAssertion<IList<KeyValuePair<string, TNode>>>(
            source.Context,
            actual => ReadObject(actual, root => Comparison.CompareAgainst(root, expected, Comparison.BuildOptions(configure))));
    }

    /// <summary>Asserts that the <see cref="JsonObject"/> is structurally equivalent to <paramref name="expected"/>.</summary>
    /// <typeparam name="TNode">The type of the values: <see cref="JsonNode"/> or a class derived from it.</typeparam>
    /// <param name="source">The assertion source of a <see cref="JsonObject"/>, which
    /// <c>Assert.That</c> takes as the list of its properties.</param>
    /// <param name="expected">The expected JSON element. Its document must not be disposed before the assertion is awaited.</param>
    /// <param name="configure">A callback that sets comparison options: ignored paths, order-insensitive arrays.</param>
    /// <param name="expectedExpression">The caller's expression for <paramref name="expected"/>.</param>
    /// <param name="configureExpression">The caller's expression for <paramref name="configure"/>.</param>
    /// <returns>The assertion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    public static IsEquivalentJsonToAssertion<IList<KeyValuePair<string, TNode>>> IsEquivalentJsonTo<TNode>(
        this IAssertionSource<IList<KeyValuePair<string, TNode>>> source,
        JsonElement expected,
        Action<JsonEquivalenceOptions>? configure = null,
        [CallerArgumentExpression(nameof(expected))] string? expectedExpression = null,
        [CallerArgumentExpression(nameof(configure))] string? configureExpression = null)
        where TNode : JsonNode?
    {
        ArgumentNullException.ThrowIfNull(source);
        AppendCall(source, expectedExpression, configureExpression);
        return new IsEquivalentJsonToAssertion<IList<KeyValuePair<string, TNode>>>(
            source.Context,
            actual => ReadObject(actual, root => Comparison.CompareAgainst(root, expected, Comparison.BuildOptions(configure))));
    }

    /// <summary>Asserts that the <see cref="JsonObject"/> is structurally equivalent to <paramref name="expected"/>.</summary>
    /// <typeparam name="TNode">The type of the values: <see cref="JsonNode"/> or a class derived from it.</typeparam>
    /// <param name="source">The assertion source of a <see cref="JsonObject"/>, which
    /// <c>Assert.That</c> takes as the list of its properties.</param>
    /// <param name="expected">The expected JSON node; <see langword="null"/> counts as the JSON value null.</param>
    /// <param name="configure">A callback that sets comparison options: ignored paths, order-insensitive arrays.</param>
    /// <param name="expectedExpression">The caller's expression for <paramref name="expected"/>.</param>
    /// <param name="configureExpression">The caller's expression for <paramref name="configure"/>.</param>
    /// <returns>The assertion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    public static IsEquivalentJsonToAssertion<IList<KeyValuePair<string, TNode>>> IsEquivalentJsonTo<TNode>(
        this IAssertionSource<IList<KeyValuePair<string, TNode>>> source,
        JsonNode? expected,
        Action<JsonEquivalenceOptions>? configure = null,
        [CallerArgumentExpression(nameof(expected))] string? expectedExpression = null,
        [CallerArgumentExpression(nameof(configure))] string? configureExpression = null)
        where TNode : JsonNode?
    {
        ArgumentNullException.ThrowIfNull(source);
        AppendCall(source, expectedExpression, configureExpression);
        return new IsEquivalentJsonToAssertion<IList<KeyValuePair<string, TNode>>>(
            source.Context,
            actual => ReadObject(actual, root => Comparison.CompareAgainst(root, expected, Comparison.BuildOptions(configure))));
    }

    /// <summary>Asserts that the <see cref="JsonArray"/> is structurally equivalent to <paramref name="expected"/>.</summary>
    /// <typeparam name="TNode">The type of the items: <see cref="JsonNode"/> or a class derived from it.</typeparam>
    /// <param name="source">The assertion source of a <see cref="JsonArray"/>, which
    /// <c>Assert.That</c> takes as the list of its items.</param>
    /// <param name="expected">The expected JSON document text.</param>
    /// <param name="configure">A callback that sets comparison options: ignored paths, order-insensitive arrays.</param>
    /// <param name="expectedExpression">The caller's expression for <paramref name="expected"/>.</param>
    /// <param name="configureExpression">The caller's expression for <paramref name="configure"/>.</param>
    /// <returns>The assertion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="expected"/> is <see langword="null"/>.</exception>
    public static IsEquivalentJsonToAssertion<IList<TNode>> IsEquivalentJsonTo<TNode>(
        this IAssertionSource<IList<TNode>> source,
        string expected,
        Action<JsonEquivalenceOptions>? configure = null,
        [CallerArgumentExpression(nameof(expected))] string? expectedExpression = null,
        [CallerArgumentExpression(nameof(configure))] string? configureExpression = null)
        where TNode : JsonNode?
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(expected);
        AppendCall(source, expectedExpression, configureExpression);
        return new IsEquivalentJsonToAssertion<IList<TNode>>(
            source.Context,
            actual => ReadArray(actual, root => Comparison.CompareAgainst(root, expected, Comparison.BuildOptions(configure))));
    }

    /// <summary>Asserts that the <see cref="JsonArray"/> is structurally equivalent to <paramref name="expected"/>.</summary>
    /// <typeparam name="TNode">The type of the items: <see cref="JsonNode"/> or a class derived from it.</typeparam>
    /// <param name="source">The assertion source of a <see cref="JsonArray"/>, which
    /// <c>Assert.That</c> takes as the list of its items.</param>
    /// <param name="expected">The expected JSON element. Its document must not be disposed before the assertion is awaited.</param>
    /// <param name="configure">A callback that sets comparison options: ignored paths, order-insensitive arrays.</param>
    /// <param name="expectedExpression">The caller's expression for <paramref name="expected"/>.</param>
    /// <param name="configureExpression">The caller's expression for <paramref name="configure"/>.</param>
    /// <returns>The assertion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    public static IsEquivalentJsonToAssertion<IList<TNode>> IsEquivalentJsonTo<TNode>(
        this IAssertionSource<IList<TNode>> source,
        JsonElement expected,
        Action<JsonEquivalenceOptions>? configure = null,
        [CallerArgumentExpression(nameof(expected))] string? expectedExpression = null,
        [CallerArgumentExpression(nameof(configure))] string? configureExpression = null)
        where TNode : JsonNode?
    {
        ArgumentNullException.ThrowIfNull(source);
        AppendCall(source, expectedExpression, configureExpression);
        return new IsEquivalentJsonToAssertion<IList<TNode>>(
            source.Context,
            actual => ReadArray(actual, root => Comparison.CompareAgainst(root, expected, Comparison.BuildOptions(configure))));
    }

    /// <summary>Asserts that the <see cref="JsonArray"/> is structurally equivalent to <paramref name="expected"/>.</summary>
    /// <typeparam name="TNode">The type of the items: <see cref="JsonNode"/> or a class derived from it.</typeparam>
    /// <param name="source">The assertion source of a <see cref="JsonArray"/>, which
    /// <c>Assert.That</c> takes as the list of its items.</param>
    /// <param name="expected">The expected JSON node; <see langword="null"/> counts as the JSON value null.</param>
    /// <param name="configure">A callback that sets comparison options: ignored paths, order-insensitive arrays.</param>
    /// <param name="expectedExpression">The caller's expression for <paramref name="expected"/>.</param>
    /// <param name="configureExpression">The caller's expression for <paramref name="configure"/>.</param>
    /// <returns>The assertion.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    public static IsEquivalentJsonToAssertion<IList<TNode>> IsEquivalentJsonTo<TNode>(
        this IAssertionSource<IList<TNode>> source,
        JsonNode? expected,
        Action<JsonEquivalenceOptions>? configure = null,
        [CallerArgumentExpression(nameof(expected))] string? expectedExpression = null,
        [CallerArgumentExpression(nameof(configure))] string? configureExpression = null)
        where TNode : JsonNode?
    {
        ArgumentNullException.ThrowIfNull(source);
        AppendCall(source, expectedExpression, configureExpression);
        return new IsEquivalentJsonToAssertion<IList<TNode>>(
            source.Context,
            actual => ReadArray(actual, root => Comparison.CompareAgainst(root, expected, Comparison.BuildOptions(configure))));
    }

    /// <summary>Adds the call to the expression that a failure shows.</summary>
    /// <typeparam name="TActual">The type of the asserted value.</typeparam>
    /// <param name="source">The assertion source.</param>
    /// <param name="expectedExpression">The caller's expression for the expected document.</param>
    /// <param name="configureExpression">The caller's expression for the options, or <see langword="null"/> without
    /// them.</param>
    private static void AppendCall<TActual>(IAssertionSource<TActual> source, string? expectedExpression, string? configureExpression)
    {
        var expression = source.Context.ExpressionBuilder.Append(".IsEquivalentJsonTo(").Append(expectedExpression);
        if (configureExpression is not null)
        {
            expression.Append(", ").Append(configureExpression);
        }

        expression.Append(')');
    }

    /// <summary>Reads a JSON text, which cannot be <see langword="null"/> or malformed.</summary>
    /// <param name="actual">The text.</param>
    /// <param name="compare">Compares the document.</param>
    /// <returns>The assertion result.</returns>
    private static AssertionResult ReadText(string? actual, Func<JsonElement, AssertionResult> compare)
        => actual is null ? AssertionResult.Failed("Actual value is null") : JsonStringSource.Assert(actual, compare);

    /// <summary>Reads a JSON element, which cannot be <see langword="default"/>.</summary>
    /// <param name="actual">The element.</param>
    /// <param name="compare">Compares the document.</param>
    /// <returns>The assertion result.</returns>
    private static AssertionResult ReadElement(JsonElement actual, Func<JsonElement, AssertionResult> compare)
        => JsonElementSource.Assert(actual, compare);

    /// <summary>Reads a JSON node.</summary>
    /// <param name="actual">The node; <see langword="null"/> counts as the JSON value null.</param>
    /// <param name="compare">Compares the document.</param>
    /// <returns>The assertion result.</returns>
    private static AssertionResult ReadNode(JsonNode? actual, Func<JsonElement, AssertionResult> compare)
        => JsonStringSource.Assert(() => JsonNodeText.Parse(actual), compare);

    /// <summary>Reads the list of the properties of a JSON object.</summary>
    /// <typeparam name="TNode">The type of the values.</typeparam>
    /// <param name="actual">The properties; <see langword="null"/> counts as the JSON value null.</param>
    /// <param name="compare">Compares the document.</param>
    /// <returns>The assertion result.</returns>
    private static AssertionResult ReadObject<TNode>(IList<KeyValuePair<string, TNode>>? actual, Func<JsonElement, AssertionResult> compare)
        where TNode : JsonNode?
        => JsonStringSource.Assert(() => JsonNodeText.Parse(actual, JsonNodeText.WriteObject), compare);

    /// <summary>Reads the list of the items of a JSON array.</summary>
    /// <param name="actual">The items; <see langword="null"/> counts as the JSON value null.</param>
    /// <param name="compare">Compares the document.</param>
    /// <returns>The assertion result.</returns>
    private static AssertionResult ReadArray(IEnumerable<JsonNode?>? actual, Func<JsonElement, AssertionResult> compare)
        => JsonStringSource.Assert(() => JsonNodeText.Parse(actual, JsonNodeText.WriteArray), compare);
}
