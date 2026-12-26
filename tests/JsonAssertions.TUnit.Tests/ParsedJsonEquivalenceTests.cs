using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Threading;
using System.Threading.Tasks;
using TUnit.Assertions.Exceptions;

namespace JsonAssertions.TUnit.Tests;

/// <summary>
/// Tests for <c>IsEquivalentJsonTo</c> with parsed JSON: a <see cref="JsonNode"/>, <see cref="JsonObject"/>,
/// <see cref="JsonArray"/> or <see cref="JsonElement"/> on either side gives the same result and the same failure as the
/// JSON text does.
/// </summary>
[Category("Smoke")]
[Timeout(5_000)]
internal sealed class ParsedJsonEquivalenceTests
{
    private const string Order = """{"id":7,"lines":[{"sku":"A","n":1},{"sku":"B","n":2}]}""";

    /// <summary>The same document: another order of the properties and another notation of a number.</summary>
    private const string SameOrder = """{"lines":[{"n":1.0,"sku":"A"},{"sku":"B","n":2}],"id":7}""";

    private const string OtherOrder = """{"id":7,"lines":[{"sku":"A","n":1},{"sku":"B","n":3}]}""";

    /// <summary>Same order of the properties, the lines the other way around.</summary>
    private const string TurnedOrder = """{"id":7,"lines":[{"sku":"B","n":2},{"sku":"A","n":1}]}""";

    /// <summary>The ways to hold an asserted document, each with the assertion on the expected document in every
    /// form.</summary>
    /// <returns>The name of the pair of forms, and the assertion with the actual and the expected text, and the
    /// options.</returns>
    public static IEnumerable<Func<(string Forms, Func<string, string, Action<JsonEquivalenceOptions>?, Task> Assertion)>> Forms()
    {
        yield return () => ("text, element", async (actual, expected, configure) => await Assert.That(actual).IsEquivalentJsonTo(Element(expected), configure));
        yield return () => ("text, node", async (actual, expected, configure) => await Assert.That(actual).IsEquivalentJsonTo(Node(expected), configure));
        yield return () => ("element, element", async (actual, expected, configure) => await Assert.That(Element(actual)).IsEquivalentJsonTo(Element(expected), configure));
        yield return () => ("element, node", async (actual, expected, configure) => await Assert.That(Element(actual)).IsEquivalentJsonTo(Node(expected), configure));
        yield return () => ("node, text", async (actual, expected, configure) => await Assert.That(Node(actual)).IsEquivalentJsonTo(expected, configure));
        yield return () => ("node, element", async (actual, expected, configure) => await Assert.That(Node(actual)).IsEquivalentJsonTo(Element(expected), configure));
        yield return () => ("node, node", async (actual, expected, configure) => await Assert.That(Node(actual)).IsEquivalentJsonTo(Node(expected), configure));
        yield return () => ("object, text", async (actual, expected, configure) => await Assert.That(Node(actual).AsObject()).IsEquivalentJsonTo(expected, configure));
        yield return () => ("object, element", async (actual, expected, configure) => await Assert.That(Node(actual).AsObject()).IsEquivalentJsonTo(Element(expected), configure));
        yield return () => ("object, object", async (actual, expected, configure) => await Assert.That(Node(actual).AsObject()).IsEquivalentJsonTo(Node(expected).AsObject(), configure));
        yield return () => ("array, text", async (actual, expected, configure) => await Assert.That(Array(actual)).IsEquivalentJsonTo($"[{expected}]", configure));
        yield return () => ("array, element", async (actual, expected, configure) => await Assert.That(Array(actual)).IsEquivalentJsonTo(Element($"[{expected}]"), configure));
        yield return () => ("array, array", async (actual, expected, configure) => await Assert.That(Array(actual)).IsEquivalentJsonTo(Array(expected), configure));
    }

    /// <summary>The same document passes, also in another order of the properties; another one fails with the path and both
    /// values, as the text form does.</summary>
    /// <param name="forms">The name of the pair of forms.</param>
    /// <param name="assertion">The assertion.</param>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    [MethodDataSource(nameof(Forms))]
    public async Task EveryForm_ComparesTheContent(string forms, Func<string, string, Action<JsonEquivalenceOptions>?, Task> assertion, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await assertion(Order, SameOrder, null);

        var path = forms.StartsWith("array", StringComparison.Ordinal) ? "[0].lines[1].n" : "lines[1].n";
        var failure = await Assert.That(() => assertion(Order, OtherOrder, null)).Throws<AssertionException>();
        await Assert.That(failure!.Message).Contains("to be JSON-equivalent to the expected document", StringComparison.Ordinal)
            .And.Contains(path, StringComparison.Ordinal);
    }

    /// <summary>The options apply in every form, and the failure names them as they are written.</summary>
    /// <param name="forms">The name of the pair of forms.</param>
    /// <param name="assertion">The assertion.</param>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    [MethodDataSource(nameof(Forms))]
    public async Task EveryForm_TakesOptions(string forms, Func<string, string, Action<JsonEquivalenceOptions>?, Task> assertion, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var ignored = forms.StartsWith("array", StringComparison.Ordinal) ? "[*].lines[*].n" : "lines[*].n";
        await assertion(Order, OtherOrder, options => options.IgnorePath(ignored));
        await assertion(Order, TurnedOrder, static options => options.IgnoreArrayOrder());

        var failure = await Assert.That(() => assertion(Order, TurnedOrder, null)).Throws<AssertionException>();
        await Assert.That(failure!.Message).Contains("lines[0]", StringComparison.Ordinal).And.Contains(", configure)", StringComparison.Ordinal);
    }

    /// <summary>The whole failure text, with the call as it is written.</summary>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    public async Task Failure_ShowsThePathAndTheCall(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var reply = Node("""{"status":"shipped"}""");
        var expected = Node("""{"status":"open"}""");

        var parsed = await Assert.That(async () => await Assert.That(reply).IsEquivalentJsonTo(expected)).Throws<AssertionException>();
        var text = await Assert.That(async () => await Assert.That("""{"status":"shipped"}""").IsEquivalentJsonTo("""{"status":"open"}""")).Throws<AssertionException>();

        await Assert.That(parsed!.Message).EndsWith("at Assert.That(reply).IsEquivalentJsonTo(expected)", StringComparison.Ordinal);
        await Assert.That(BeforeTheCall(parsed.Message)).IsEqualTo(BeforeTheCall(text!.Message));
    }

    /// <summary>The items of a list are compared like any other value.</summary>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    public async Task ItemOfAList_IsCompared(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var orders = Array(Order);
        List<JsonElement> elements = [Element(OtherOrder), Element(Order)];

        await Assert.That(orders[0]).IsEquivalentJsonTo(SameOrder);
        await Assert.That(orders).ItemAt(0).Satisfies(static item => item.IsEquivalentJsonTo(Node(SameOrder)));
        await Assert.That(orders).All().Satisfy(static item => item.IsEquivalentJsonTo(Element(SameOrder)));
        await Assert.That(elements).LastItem().Satisfies(static item => item.IsEquivalentJsonTo(SameOrder));

        var failure = await Assert.That(async () => await Assert.That(elements).ItemAt(0).Satisfies(static item => item.IsEquivalentJsonTo(SameOrder))).Throws<AssertionException>();
        await Assert.That(failure!.Message).Contains("lines[1].n", StringComparison.Ordinal);
    }

    /// <summary>A <see langword="null"/> node is the JSON value null, on either side, as <see cref="JsonNode.Parse(string, JsonNodeOptions?, JsonDocumentOptions)"/>
    /// gives it.</summary>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    public async Task NullNode_IsTheJsonNull(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        JsonNode? parsed = JsonNode.Parse("null");
        JsonObject? noObject = null;
        JsonArray? noArray = null;

        await Assert.That(parsed).IsEquivalentJsonTo("null");
        await Assert.That(parsed).IsEquivalentJsonTo(parsed);
        await Assert.That("null").IsEquivalentJsonTo(parsed);
        await Assert.That(noObject!).IsEquivalentJsonTo("null");
        await Assert.That(noArray!).IsEquivalentJsonTo(parsed);
        await Assert.That(async () => await Assert.That(parsed).IsEquivalentJsonTo("{}")).Throws<AssertionException>();
        await Assert.That(async () => await Assert.That(Node("{}")).IsEquivalentJsonTo(parsed)).Throws<AssertionException>();
    }

    /// <summary>A list of nodes or of properties that is not a <see cref="JsonArray"/> or a <see cref="JsonObject"/> is
    /// compared as one, and its nodes stay in their own documents.</summary>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    public async Task OtherLists_AreComparedAsAnArrayOrAnObject(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var order = Node(Order).AsObject();
        List<JsonNode?> items = [.. order["lines"]!.AsArray(), null];
        List<KeyValuePair<string, JsonNode?>> properties = [.. order.Where(static property => property.Key is "id"), new("note", null)];

        await Assert.That(items).IsEquivalentJsonTo("""[{"sku":"A","n":1},{"sku":"B","n":2},null]""");
        await Assert.That(properties).IsEquivalentJsonTo("""{"id":7,"note":null}""");
        await Assert.That(order).IsEquivalentJsonTo(Order);
    }

    /// <summary>A failure of the source keeps its exception, and a value that is not a document says so.</summary>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    public async Task NoDocument_SaysWhy(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string? nothing = null;
        Func<JsonNode> broken = static () => throw new InvalidOperationException("no reply");

        var thrown = await Assert.That(async () => await Assert.That(broken).IsEquivalentJsonTo("{}")).Throws<AssertionException>();
        await Assert.That(thrown!.Message).Contains("threw System.InvalidOperationException", StringComparison.Ordinal);
        await Assert.That(thrown.InnerException).IsTypeOf<InvalidOperationException>();

        var missing = await Assert.That(async () => await Assert.That(nothing!).IsEquivalentJsonTo(Node("{}"))).Throws<AssertionException>();
        await Assert.That(missing!.Message).Contains("but Actual value is null", StringComparison.Ordinal);

        var malformed = await Assert.That(async () => await Assert.That("{").IsEquivalentJsonTo(Node("{}"))).Throws<AssertionException>();
        await Assert.That(malformed!.Message).Contains("but the value is not valid JSON: ", StringComparison.Ordinal);

        var element = await Assert.That(async () => await Assert.That(default(JsonElement)).IsEquivalentJsonTo(Node("{}"))).Throws<AssertionException>();
        await Assert.That(element!.Message).Contains("but the JsonElement is default: it holds no JSON value", StringComparison.Ordinal);

        var expected = await Assert.That(async () => await Assert.That(Node("{}")).IsEquivalentJsonTo("{")).Throws<AssertionException>();
        await Assert.That(expected!.Message).Contains("but the expected document is not valid JSON: ", StringComparison.Ordinal);
    }

    /// <summary>A node with a value that JSON cannot hold or of a type that the serializer does not support, or a list with
    /// two properties of one name, fails with the reason and the side it is on, instead of with an exception of the
    /// serializer.</summary>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    public async Task NodeWithoutJson_SaysWhy(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var infinite = new JsonObject { ["rate"] = double.PositiveInfinity };
        List<KeyValuePair<string, JsonNode?>> twice = [new("id", 1), new("id", 2)];
        var tooDeep = Enumerable.Range(0, 1001).Aggregate((JsonNode)1, static (inner, _) => new JsonArray(inner));
        var options = new JsonSerializerOptions { TypeInfoResolver = JsonTypeInfoResolver.Combine() };
        var unsupported = JsonValue.Create((nint)1, JsonMetadataServices.CreateValueInfo<nint>(options, JsonMetadataServices.GetUnsupportedTypeConverter<nint>()));

        var actual = await Assert.That(async () => await Assert.That(infinite).IsEquivalentJsonTo("{}")).Throws<AssertionException>();
        await Assert.That(actual!.Message).Contains("but the value is not valid JSON: .NET number values such as positive and negative infinity", StringComparison.Ordinal);

        var expected = await Assert.That(async () => await Assert.That("{}").IsEquivalentJsonTo(infinite)).Throws<AssertionException>();
        await Assert.That(expected!.Message).Contains("but the expected document is not valid JSON: .NET number values", StringComparison.Ordinal);

        var properties = await Assert.That(async () => await Assert.That(twice).IsEquivalentJsonTo("{}")).Throws<AssertionException>();
        await Assert.That(properties!.Message).Contains("but the value is not valid JSON: The property 'id' is in the list more than once.", StringComparison.Ordinal);

        var deep = await Assert.That(async () => await Assert.That(tooDeep).IsEquivalentJsonTo("[]")).Throws<AssertionException>();
        await Assert.That(deep!.Message).Contains("but the value is not valid JSON: ", StringComparison.Ordinal);

        var pointer = await Assert.That(async () => await Assert.That(unsupported).IsEquivalentJsonTo("0")).Throws<AssertionException>();
        await Assert.That(pointer!.Message).Contains("but the value is not valid JSON: ", StringComparison.Ordinal);
    }

    /// <summary>The exceptions of a converter that cannot write its value.</summary>
    /// <returns>The exceptions.</returns>
    public static IEnumerable<Func<Exception>> ConverterExceptions()
    {
        yield return static () => new InvalidOperationException("no ids today");
        yield return static () => new JsonException("no ids today");
        yield return static () => new FormatException("no ids today");
        yield return static () => new KeyNotFoundException("no ids today");
    }

    /// <summary>A converter that is canceled ends the assertion with that exception, not with a failure.</summary>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    public async Task ConverterThatIsCanceled_IsNoFailure(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var node = JsonValue.Create(Guid.Empty, JsonMetadataServices.CreateValueInfo<Guid>(new JsonSerializerOptions { TypeInfoResolver = JsonTypeInfoResolver.Combine() }, new BrokenConverter(new OperationCanceledException())));

        await Assert.That(async () => await Assert.That(node).IsEquivalentJsonTo("1")).ThrowsExactly<OperationCanceledException>();
    }

    /// <summary>A failure on a node that cannot be written keeps the exception of the converter, whichever side the node is on:
    /// its stack trace shows where the converter threw.</summary>
    /// <param name="thrown">What the converter throws: also a <see cref="JsonException"/> of its own, or an exception that has
    /// nothing to do with JSON.</param>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    [MethodDataSource(nameof(ConverterExceptions))]
    public async Task ConverterThatThrows_IsTheInnerException(Exception thrown, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var node = JsonValue.Create(Guid.Empty, JsonMetadataServices.CreateValueInfo<Guid>(new JsonSerializerOptions { TypeInfoResolver = JsonTypeInfoResolver.Combine() }, new BrokenConverter(thrown)));

        var actual = await Assert.That(async () => await Assert.That(node).IsEquivalentJsonTo("1")).Throws<AssertionException>();
        await Assert.That(actual!.Message).Contains("but the value is not valid JSON: no ids today", StringComparison.Ordinal);
        await Assert.That(actual.InnerException).IsSameReferenceAs(thrown);
        await Assert.That(actual.InnerException!.StackTrace).Contains(nameof(BrokenConverter), StringComparison.Ordinal);

        var expected = await Assert.That(async () => await Assert.That("1").IsEquivalentJsonTo(node)).Throws<AssertionException>();
        await Assert.That(expected!.Message).Contains("but the expected document is not valid JSON: no ids today", StringComparison.Ordinal);
        await Assert.That(expected.InnerException).IsSameReferenceAs(thrown);
        await Assert.That(expected.InnerException!.StackTrace).Contains(nameof(BrokenConverter), StringComparison.Ordinal);
    }

    /// <summary>A list whose items cannot be <see langword="null"/>, or are all of one kind, is compared as an array, and such
    /// a list of properties as an object.</summary>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    public async Task ListOfOneNodeType_IsCompared(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        List<JsonNode> items = [1, "two"];
        List<JsonObject> orders = [new() { ["id"] = 1 }, new() { ["id"] = 2 }];
        List<KeyValuePair<string, JsonNode>> properties = [new("id", 1), new("status", "open")];
        using var expected = JsonDocument.Parse("""[1,"two"]""");

        await Assert.That(items).IsEquivalentJsonTo("""[1,"two"]""");
        await Assert.That(items).IsEquivalentJsonTo(expected.RootElement);
        await Assert.That(items).IsEquivalentJsonTo(new JsonArray("two", 1), static options => options.IgnoreArrayOrder());
        await Assert.That(orders).IsEquivalentJsonTo("""[{"id":1},{"id":2}]""");
        await Assert.That(properties).IsEquivalentJsonTo("""{"status":"open","id":1}""");
        await Assert.That(properties).IsEquivalentJsonTo(Node("""{"status":"open","id":1}"""));

        var failure = await Assert.That(async () => await Assert.That(orders).IsEquivalentJsonTo("""[{"id":1},{"id":3}]""")).Throws<AssertionException>();
        await Assert.That(failure!.Message).Contains("at '[1].id' the value differs", StringComparison.Ordinal);
    }

    /// <summary>A failure shows the text of a node as it is, like that of a JSON text: accents, quotes and angle brackets are
    /// not escaped.</summary>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    public async Task Failure_ShowsTheTextOfANodeUnescaped(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        const string Json = """{"note":{"text":"it's café <b> & \u20AC"}}""";
        var node = Node(Json);

        var fromNode = await Assert.That(async () => await Assert.That(node).IsEquivalentJsonTo("""{"note":1}""")).Throws<AssertionException>();
        await Assert.That(fromNode!.Message).Contains("""{"text":"it's café <b> & €"}""", StringComparison.Ordinal);

        var fromExpected = await Assert.That(async () => await Assert.That("""{"note":1}""").IsEquivalentJsonTo(node)).Throws<AssertionException>();
        await Assert.That(fromExpected!.Message).Contains("""{"text":"it's café <b> & €"}""", StringComparison.Ordinal);
    }

    /// <summary>An expected element without a document fails like an asserted one, instead of with an exception of
    /// <see cref="JsonElement"/>.</summary>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    public async Task ExpectedElementWithoutADocument_SaysSo(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var failure = await Assert.That(async () => await Assert.That(Node("{}")).IsEquivalentJsonTo(default(JsonElement))).Throws<AssertionException>();
        await Assert.That(failure!.Message).Contains("but the expected JsonElement is default: it holds no JSON value", StringComparison.Ordinal);
    }

    /// <summary>A node deeper than a JSON reader takes by default is compared all the same.</summary>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    public async Task DeepNode_IsCompared(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await Assert.That(Nested(1)).IsEquivalentJsonTo(Nested(1));
        await Assert.That(async () => await Assert.That(Nested(1)).IsEquivalentJsonTo(Nested(2))).Throws<AssertionException>();

        static JsonNode Nested(int value) => Enumerable.Range(0, 200).Aggregate((JsonNode)value, static (inner, _) => new JsonArray(inner));
    }

    /// <summary>A node with as many levels as can be written is compared, of arrays as well as of objects.</summary>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    public async Task DeepestNode_IsCompared(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await Assert.That(Arrays(1000)).IsEquivalentJsonTo(Arrays(1000));
        await Assert.That(Objects(1000)).IsEquivalentJsonTo(Objects(1000));

        static JsonNode Arrays(int count) => Enumerable.Range(0, count).Aggregate((JsonNode)1, static (inner, _) => new JsonArray(inner));
        static JsonNode Objects(int count) => Enumerable.Range(0, count).Aggregate((JsonNode)1, static (inner, _) => new JsonObject { ["a"] = inner });
    }

    /// <summary>A list is written as deep as a node: also with a value whose converter writes more levels than the serializer
    /// takes by default.</summary>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    public async Task DeepValueInAList_IsCompared(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var options = new JsonSerializerOptions { TypeInfoResolver = JsonTypeInfoResolver.Combine() };
        var deep = JsonValue.Create(70, JsonMetadataServices.CreateValueInfo<int>(options, new LevelsConverter()))!;
        List<JsonNode?> items = [deep, null];
        List<KeyValuePair<string, JsonNode?>> properties = [new("deep", deep), new("none", null)];

        await Assert.That(items).IsEquivalentJsonTo(new JsonArray(Levels(70), null));
        await Assert.That(properties).IsEquivalentJsonTo(new JsonObject { ["none"] = null, ["deep"] = Levels(70) });

        static JsonNode Levels(int count) => Enumerable.Range(1, count - 1).Aggregate((JsonNode)new JsonArray(), static (inner, _) => new JsonArray(inner));
    }

    /// <summary>The assertion goes on after <c>And</c>, and awaiting it gives the asserted value.</summary>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    public async Task Chain_GoesOnWithTheNode(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var order = Node(Order);

        var asserted = await Assert.That(order).IsNotNull().And.IsEquivalentJsonTo(SameOrder).And.IsEquivalentJsonTo(Element(Order));

        await Assert.That(asserted).IsSameReferenceAs(order);
    }

    /// <summary>The cases where the assertion and <c>DeepEquals</c> say something else, as the README lists them for
    /// JSONA002.</summary>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    public async Task DeepEquals_DiffersInTheListedCases(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var repeated = Element("""{"a":1,"a":2}""");
        var once = Element("""{"a":2}""");
        await Assert.That(JsonElement.DeepEquals(repeated, once)).IsFalse();
        await Assert.That(repeated).IsEquivalentJsonTo(once);
        var repeatedNode = Node("""{"a":1,"a":2}""");
        await Assert.That(() => JsonNode.DeepEquals(repeatedNode, Node("""{"a":2}"""))).Throws<ArgumentException>();
        await Assert.That(Node("""{"a":1,"a":2}""")).IsEquivalentJsonTo(once);

        foreach (var (text, value) in ((string, JsonNode)[])[
            ("\"1970-01-01T00:00:00Z\"", DateTimeOffset.UnixEpoch),
            ("\"1970-01-01T00:00:00.000Z\"", DateTime.UnixEpoch),
            ("\"AAAAAAAA-0000-0000-0000-000000000000\"", new Guid("aaaaaaaa-0000-0000-0000-000000000000")),
            ("0.10000000000000001", 0.1),
            ("0.10000000149011612", 0.1f)])
        {
            await Assert.That(JsonNode.DeepEquals(Node(text), value)).IsTrue();
            await Assert.That(async () => await Assert.That(Node(text)).IsEquivalentJsonTo(value)).Throws<AssertionException>();
        }

        foreach (var number in (double[])[double.NaN, double.PositiveInfinity])
        {
            JsonNode node = number;
            await Assert.That(JsonNode.DeepEquals(node, number)).IsTrue();
            await Assert.That(async () => await Assert.That(node).IsEquivalentJsonTo((JsonNode)number)).Throws<AssertionException>();
        }

        var lower = Node("""{"a":1}""");
        var anyCase = JsonNode.Parse("""{"A":1}""", new JsonNodeOptions { PropertyNameCaseInsensitive = true });
        await Assert.That(JsonNode.DeepEquals(lower, anyCase)).IsTrue();
        await Assert.That(async () => await Assert.That(lower).IsEquivalentJsonTo(anyCase)).Throws<AssertionException>();

        await Assert.That(JsonNode.DeepEquals(Levels(1001), Levels(1001))).IsTrue();
        await Assert.That(async () => await Assert.That(Levels(1001)).IsEquivalentJsonTo(Levels(1001))).Throws<AssertionException>();

        JsonNode half = "a\uD83D";
        JsonNode replaced = "a\uFFFD";
        await Assert.That(JsonNode.DeepEquals(half, replaced)).IsFalse();
        await Assert.That(half).IsEquivalentJsonTo(replaced);

        static JsonNode Levels(int count) => Enumerable.Range(0, count).Aggregate((JsonNode)1, static (inner, _) => new JsonArray(inner));
    }

    private static string BeforeTheCall(string message) => message[..message.IndexOf("at Assert.That", StringComparison.Ordinal)];

    private static JsonNode Node(string json) => JsonNode.Parse(json)!;

    private static JsonArray Array(string item) => [JsonNode.Parse(item)];

    private static JsonElement Element(string json) => JsonElement.Parse(json);

    /// <summary>A converter that cannot write its value.</summary>
    /// <param name="thrown">The exception it throws.</param>
    private sealed class BrokenConverter(Exception thrown) : JsonConverter<Guid>
    {
        /// <inheritdoc />
        public override Guid Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.GetGuid();

        /// <inheritdoc />
        public override void Write(Utf8JsonWriter writer, Guid value, JsonSerializerOptions options) => throw thrown;
    }

    /// <summary>A converter that writes a number as that many arrays, one inside the other.</summary>
    private sealed class LevelsConverter : JsonConverter<int>
    {
        /// <inheritdoc />
        public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.GetInt32();

        /// <inheritdoc />
        public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
        {
            for (var level = 0; level < value; level++)
            {
                writer.WriteStartArray();
            }

            for (var level = 0; level < value; level++)
            {
                writer.WriteEndArray();
            }
        }
    }
}
