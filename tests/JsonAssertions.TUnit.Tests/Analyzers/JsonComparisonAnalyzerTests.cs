using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using JsonAssertions.Analyzers;
using JsonAssertions.CodeFixes;

namespace JsonAssertions.TUnit.Tests.Analyzers;

/// <summary>
/// Tests for <c>JSONA001</c> (parsed JSON compared with <c>IsEqualTo</c> or <c>IsEquivalentTo</c>) and <c>JSONA002</c>
/// (<c>IsTrue()</c> after <c>DeepEquals</c>), and for their code fix.
/// </summary>
[Category("Analyzer")]
[Timeout(60_000)]
internal sealed class JsonComparisonAnalyzerTests
{
    /// <summary>Builds a snippet: a class with values of every JSON type and a test with the statements.</summary>
    /// <param name="statements">The statements of the test.</param>
    /// <returns>The source.</returns>
    private static string Snippet(string statements) => AnalyzerHarness.Usings + $$"""
        public class Tests
        {
            private readonly JsonElement element = default;
            private readonly JsonElement? maybe = null;
            private readonly JsonDocument document = JsonDocument.Parse("1");
            private readonly JsonDocument? noDocument = null;
            private readonly JsonNode node = 1;
            private readonly JsonObject obj = [];
            private readonly JsonArray array = [];
            private readonly JsonValue value = JsonValue.Create(1);
            private readonly List<JsonNode?> nodes = [];
            private readonly List<JsonNode> items = [];
            private readonly List<KeyValuePair<string, JsonNode>> pairs = [];
            private readonly KeyValuePair<string, JsonArray> pair = new("lines", []);
            private readonly List<JsonElement> elements = [];
            private readonly List<JsonArray> arrays = [];
            private readonly List<JsonObject> objects = [];
            private readonly string? text = null;
            private readonly CollectionOrdering ordering = CollectionOrdering.Matching;
            private readonly Both both = new();

            [Test]
            public async Task Test()
            {
                {{statements}}
            }

            private static Task RetryAsync(Func<Task> check) => check();

            private static Task RetryAsync(Func<Task<bool>> check) => check();

            private static Task ReadAsync(Func<Task<object?>> read) => read();

            private static Task ReadNodeAsync(Func<Task<JsonNode?>> read) => read();

            private static Task ReadPropertiesAsync(Func<Task<IList<KeyValuePair<string, JsonNode?>>?>> read) => read();

            private sealed class Both
            {
                public static implicit operator JsonNode(Both value) => 1;

                public static implicit operator string(Both value) => "1";
            }
        }

        public static class Checks
        {
            public static Assertion<TValue> Audited<TValue>(this Assertion<TValue> assertion) => assertion;

            public static Task PollAsync(Func<Task> check) => check();

            public static Task PollAsync(Func<Task<JsonElement>> read) => read();

            public static Task PollBothAsync(Func<Task> first, Func<Task> second) => Task.WhenAll(first(), second());

            public static Task PollBothAsync(Func<Task<JsonElement>> first, Func<Task<JsonElement>> second) => Task.WhenAll(first(), second());
        }
        """;

    /// <summary>Every pair of JSON types is reported, whichever way TUnit takes the asserted value.</summary>
    [Test]
    [Arguments("await Assert.That(element).{|JSONA001:IsEqualTo|}(element);")]
    [Arguments("await Assert.That(element).{|JSONA001:IsEquivalentTo|}(element);")]
    [Arguments("await Assert.That(element).{|JSONA001:IsEquivalentTo|}(node);")]
    [Arguments("await Assert.That(maybe).{|JSONA001:IsEquivalentTo|}(element);")]
    [Arguments("await Assert.That(element).{|JSONA001:IsEquivalentTo|}(maybe);")]
    [Arguments("await Assert.That(document).{|JSONA001:IsEqualTo|}(document);")]
    [Arguments("await Assert.That(document).{|JSONA001:IsEquivalentTo|}(element);")]
    [Arguments("await Assert.That(node).{|JSONA001:IsEqualTo|}(node);")]
    [Arguments("await Assert.That(node).{|JSONA001:IsEquivalentTo|}(obj);")]
    [Arguments("await Assert.That(value).{|JSONA001:IsEquivalentTo|}(value);")]
    [Arguments("await Assert.That(obj).{|JSONA001:IsEqualTo|}(obj);")]
    [Arguments("await Assert.That(obj).{|JSONA001:IsEquivalentTo|}(obj);")]
    [Arguments("await Assert.That(obj).{|JSONA001:IsEquivalentTo|}(node);")]
    [Arguments("await Assert.That(array).{|JSONA001:IsEqualTo|}(array);")]
    [Arguments("await Assert.That(array).{|JSONA001:IsEquivalentTo|}(array);")]
    [Arguments("await Assert.That(array).{|JSONA001:IsEquivalentTo|}(array, CollectionOrdering.Matching);")]
    [Arguments("await Assert.That(array).{|JSONA001:IsEquivalentTo|}(array, CollectionOrdering.Any);")]
    [Arguments("await Assert.That(nodes).{|JSONA001:IsEquivalentTo|}(array);")]
    [Arguments("await Assert.That(() => node).{|JSONA001:IsEquivalentTo|}(node);")]
    [Arguments("await Assert.That(node).IsNotNull().And.{|JSONA001:IsEquivalentTo|}(node);")]
    [Arguments("await Assert.That(node).{|JSONA001:IsEquivalentTo|}(node).Because(\"the reply is the request\");")]
    [Arguments("await Assert.That(node).{|JSONA001:IsEquivalentTo|}(node).IgnoringMember(\"Options\");")]
    [Arguments("await Assert.That(node).{|JSONA001:IsEquivalentTo|}((JsonNode)1);")]
    [Arguments("await AssertionExtensions.{|JSONA001:IsEquivalentTo|}(Assert.That(node), node);")]
    [Arguments("await Assert.That(array).ItemAt(0).Satisfies(item => item.{|JSONA001:IsEqualTo|}(node));")]
    [Arguments("await Assert.That(elements).LastItem().Satisfies(item => item.{|JSONA001:IsEquivalentTo|}(element));")]
    [Arguments("await Assert.That(objects).ItemAt(0).Satisfies(item => item.{|JSONA001:IsEquivalentTo|}(obj));")]
    [Arguments("await Assert.That(Task.FromResult(node)).{|JSONA001:IsEqualTo|}(node);")]
    [Arguments("await Assert.That(node)?{|JSONA001:.IsEquivalentTo(node)|}!;")]
    [Arguments("await Assert.That(array).{|JSONA001:IsEqualTo|}(array).And.IsEquivalentTo(array).Using(JsonNode.DeepEquals);")]
    public Task ParsedJson_IsReported(string statement, CancellationToken cancellationToken)
        => AnalyzerHarness.VerifyAsync(new JsonComparisonAnalyzer(), [Snippet(statement)], cancellationToken);

    /// <summary>Not reported: a side that is not parsed JSON, no document at all, a comparison the test describes itself, and
    /// other assertions.</summary>
    [Test]
    [Arguments("await Assert.That(element).IsEquivalentJsonTo(element);")]
    [Arguments("await Assert.That(node).IsEqualTo(1);")]
    [Arguments("await Assert.That(node).IsEquivalentTo(1);")]
    [Arguments("await Assert.That(node).IsEqualTo(null);")]
    [Arguments("await Assert.That(node).IsEquivalentTo(null);")]
    [Arguments("await Assert.That(node).IsEqualTo((JsonNode?)null);")]
    [Arguments("await Assert.That(element).IsEqualTo(default);")]
    [Arguments("await Assert.That(element).IsEqualTo(default(JsonElement));")]
    [Arguments("await Assert.That(\"{}\").IsEqualTo(\"{}\");")]
    [Arguments("await Assert.That(element.GetRawText()).IsEqualTo(element.GetRawText());")]
    [Arguments("await Assert.That(new object()).IsEqualTo(node);")]
    [Arguments("await Assert.That(node).IsSameReferenceAs(node);")]
    [Arguments("await Assert.That(node).IsNotEqualTo(node);")]
    [Arguments("await Assert.That(array).IsEquivalentTo(nodes);")]
    [Arguments("await Assert.That(array).IsEquivalentTo([node, null]);")]
    [Arguments("await Assert.That(array).IsEquivalentTo(array, ordering);")]
    [Arguments("await Assert.That(array).IsEquivalentTo(array, EqualityComparer<JsonNode?>.Default);")]
    [Arguments("await Assert.That(array).IsEquivalentTo(array).Using(JsonNode.DeepEquals);")]
    [Arguments("await (Assert.That(array).IsEquivalentTo(array)).Using(JsonNode.DeepEquals);")]
    [Arguments("await (Assert.That(array).IsEquivalentTo(array)!).Using(JsonNode.DeepEquals);")]
    [Arguments("await (Assert.That(array).IsEquivalentTo(array))?.Using(JsonNode.DeepEquals)!;")]
    [Arguments("await Assert.That(array)?.IsEquivalentTo(array).Using(JsonNode.DeepEquals)!;")]
    [Arguments("await ((TUnit.Assertions.Conditions.IsEquivalentToAssertion<IList<JsonNode?>, JsonNode?>)Assert.That(array).IsEquivalentTo(array).Because(\"it echoes\")).Using(JsonNode.DeepEquals);")]
    [Arguments("await Assert.That(obj).IsEquivalentTo(obj, CollectionOrdering.Matching);")]
    [Arguments("await Assert.That(objects).ItemAt(0).Satisfies(item => item.IsEquivalentTo(obj, CollectionOrdering.Matching));")]
    [Arguments("await Assert.That(() => array).IsEquivalentTo(array);")]
    [Arguments("await Assert.That(pair).Member(item => item.Value, lines => lines.IsEquivalentTo(array));")]
    [Arguments("await Assert.That(new List<int>()).IsEquivalentTo(new List<int>());")]
    [Arguments("await Assert.That(new List<KeyValuePair<string, int>>()).IsEquivalentTo(new List<KeyValuePair<string, int>>());")]
    [Arguments("await Assert.That(new List<KeyValuePair<int, JsonNode>>()).IsEqualTo(new List<KeyValuePair<int, JsonNode>>());")]
    [Arguments("await Assert.That((int?)1).IsEqualTo(1);")]
    [Arguments("await Assert.That(array).ItemAt(0).IsEqualTo(node);")]
    [Arguments("await Assert.That(pair).HasProperty(item => item.Value).IsEqualTo(array);")]
    [Arguments("await Assert.That(elements).LastItem().IsEqualTo(element);")]
    [Arguments("await Assert.That(array).Count().IsEqualTo(1);")]
    [Arguments("IsEqualTo(node, node);\n        static void IsEqualTo(JsonNode actual, JsonNode expected) => actual.ToJsonString();")]
    public Task OtherComparisons_AreNotReported(string statement, CancellationToken cancellationToken)
        => AnalyzerHarness.VerifyAsync(new JsonComparisonAnalyzer(), [Snippet(statement)], cancellationToken);

    /// <summary><c>IsTrue()</c> on the result of either <c>DeepEquals</c> is reported.</summary>
    [Test]
    [Arguments("await {|JSONA002:Assert.That(JsonNode.DeepEquals(node, node)).IsTrue()|};")]
    [Arguments("await {|JSONA002:Assert.That(JsonElement.DeepEquals(element, element)).IsTrue()|};")]
    [Arguments("await {|JSONA002:Assert.That(JsonNode.DeepEquals(obj, array)).IsTrue()|}.Because(\"they are the same\");")]
    public Task DeepEqualsIsTrue_IsReported(string statement, CancellationToken cancellationToken)
        => AnalyzerHarness.VerifyAsync(new JsonComparisonAnalyzer(), [Snippet(statement)], cancellationToken);

    /// <summary>Not reported: another result, another method, and a value compared with nothing.</summary>
    [Test]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node, node)).IsFalse();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node, null)).IsTrue();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(null, node)).IsTrue();")]
    [Arguments("await Assert.That(node is null).IsTrue();")]
    [Arguments("await Assert.That(node.Equals(node)).IsTrue();")]
    [Arguments("await Assert.That(DeepEquals(node, node)).IsTrue();\n        static bool DeepEquals(JsonNode a, JsonNode b) => a == b;")]
    [Arguments("var source = Assert.That(JsonNode.DeepEquals(node, node));\n        await source.IsTrue();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node, node)).IsEqualTo(true).And.IsTrue();")]
    [Arguments("await Check(JsonNode.DeepEquals(node, node)).IsTrue();\n        static IAssertionSource<bool> Check(bool value) => Assert.That(value);")]
    [Arguments("await That(JsonNode.DeepEquals(node, node)).IsTrue();\n        static IAssertionSource<bool> That(bool value) => Assert.That(value);")]
    [Arguments("IsTrue(JsonNode.DeepEquals(node, node));\n        static void IsTrue(bool value) => _ = value;")]
    public Task OtherChecks_AreNotReported(string statement, CancellationToken cancellationToken)
        => AnalyzerHarness.VerifyAsync(new JsonComparisonAnalyzer(), [Snippet(statement)], cancellationToken);

    /// <summary>The fix, with its result for each form.</summary>
    [Test]
    [Arguments("await Assert.That(element).{|JSONA001:IsEqualTo|}(element);", "await Assert.That(element).IsEquivalentJsonTo(element);")]
    [Arguments("await Assert.That(node).{|JSONA001:IsEqualTo<JsonNode>|}(node);", "await Assert.That(node).IsEquivalentJsonTo(node);")]
    [Arguments("await Assert.That(obj).{|JSONA001:IsEquivalentTo|}(node);", "await Assert.That(obj).IsEquivalentJsonTo(node);")]
    [Arguments("await Assert.That(document).{|JSONA001:IsEquivalentTo|}(document);", "await Assert.That(document.RootElement).IsEquivalentJsonTo(document.RootElement);")]
    [Arguments("await Assert.That(node).{|JSONA001:IsEquivalentTo|}(await Task.FromResult(document));", "await Assert.That(node).IsEquivalentJsonTo((await Task.FromResult(document)).RootElement);")]
    [Arguments("await Assert.That(array).{|JSONA001:IsEqualTo|}(array);", "await Assert.That(array).IsEquivalentJsonTo(array);")]
    [Arguments("await Assert.That(array).{|JSONA001:IsEquivalentTo|}(array, CollectionOrdering.Matching);", "await Assert.That(array).IsEquivalentJsonTo(array);")]
    [Arguments("await Assert.That(array).{|JSONA001:IsEquivalentTo|}(array);", "await Assert.That(array).IsEquivalentJsonTo(array, static options => options.IgnoreArrayOrder());")]
    [Arguments("await Assert.That(array).{|JSONA001:IsEquivalentTo|}(ordering: CollectionOrdering.Any, expected: array);", "await Assert.That(array).IsEquivalentJsonTo(expected: array, static options => options.IgnoreArrayOrder());")]
    [Arguments("await Assert.That(obj).{|JSONA001:IsEquivalentTo|}(obj, CollectionOrdering.Any);", "await Assert.That(obj).IsEquivalentJsonTo(obj);")]
    [Arguments("await Assert.That(array).ItemAt(0).Satisfies(item => item.{|JSONA001:IsEqualTo|}(node));", "await Assert.That(array).ItemAt(0).Satisfies(item => item.IsEquivalentJsonTo(node));")]
    [Arguments("await Assert.That(elements).LastItem().Satisfies(item => item.{|JSONA001:IsEquivalentTo|}(element));", "await Assert.That(elements).LastItem().Satisfies(item => item.IsEquivalentJsonTo(element));")]
    [Arguments("await Assert.That(items).{|JSONA001:IsEquivalentTo|}(array);", "await Assert.That(items).IsEquivalentJsonTo(array, static options => options.IgnoreArrayOrder());")]
    [Arguments("await Assert.That(pairs).{|JSONA001:IsEquivalentTo|}(obj);", "await Assert.That(pairs).IsEquivalentJsonTo(obj);")]
    [Arguments("await Assert.That(nodes).All().Satisfy(item => item.{|JSONA001:IsEqualTo|}(node));", "await Assert.That(nodes).All().Satisfy(item => item.IsEquivalentJsonTo(node));")]
    [Arguments("await Assert.That(elements).All().Satisfy(item => item.{|JSONA001:IsEqualTo|}(element).And.{|JSONA001:IsEquivalentTo|}(element));", "await Assert.That(elements).All().Satisfy(item => item.IsEquivalentJsonTo(element).And.IsEquivalentJsonTo(element));")]
    [Arguments(
        "await Assert.That(array).{|JSONA001:IsEquivalentTo|}(\n            array\n        );",
        "await Assert.That(array).IsEquivalentJsonTo(\n            array, static options => options.IgnoreArrayOrder()\n        );")]
    [Arguments(
        "await Assert.That(array).{|JSONA001:IsEquivalentTo|}(\n            array /* the request */,\n            CollectionOrdering.Matching\n        );",
        "await Assert.That(array).IsEquivalentJsonTo(\n            array /* the request */\n        );")]
    [Arguments(
        "await Assert.That(array).{|JSONA001:IsEquivalentTo|}(\n            array // the request\n        );",
        "await Assert.That(array).IsEquivalentJsonTo(\n            array, static options => options.IgnoreArrayOrder() // the request\n        );")]
    [Arguments("await Assert.That(() => node).{|JSONA001:IsEquivalentTo|}(node);", "await Assert.That(() => node).IsEquivalentJsonTo(node);")]
    [Arguments(
        "await Assert.That(node).IsNotNull()\n            .And.{|JSONA001:IsEquivalentTo|}(\n                node /* the request */)\n            .Because(\"it echoes\"); // checked",
        "await Assert.That(node).IsNotNull()\n            .And.IsEquivalentJsonTo(\n                node /* the request */)\n            .Because(\"it echoes\"); // checked")]
    [Arguments("await Assert.That(node).{|JSONA001:IsEqualTo|}(node).And.{|JSONA001:IsEquivalentTo|}(obj);", "await Assert.That(node).IsEquivalentJsonTo(node).And.IsEquivalentJsonTo(obj);")]
    [Arguments("await Assert.That(node).{|JSONA001:IsEqualTo|}(node[\"a\"]!);", "await Assert.That(node).IsEquivalentJsonTo(node[\"a\"]!);")]
    [Arguments("await Assert.That((node)).{|JSONA001:IsEqualTo|}((JsonNode.Parse(\"{}\")!));", "await Assert.That((node)).IsEquivalentJsonTo((JsonNode.Parse(\"{}\")!));")]
    [Arguments("await Assert.That(noDocument!).{|JSONA001:IsEqualTo|}(noDocument!);", "await Assert.That(noDocument!.RootElement).IsEquivalentJsonTo(noDocument!.RootElement);")]
    [Arguments("await Assert.That(arrays).ItemAt(0).Satisfies(item => item.{|JSONA001:IsEquivalentTo|}(array));", "await Assert.That(arrays).ItemAt(0).Satisfies(item => item.IsEquivalentJsonTo(array, static options => options.IgnoreArrayOrder()));")]
    [Arguments("await Assert.That(async () => array).{|JSONA001:IsEquivalentTo|}(array, CollectionOrdering.Matching);", "await Assert.That(async () => array).IsEquivalentJsonTo(array);")]
    [Arguments("var same = await Assert.That(node).{|JSONA001:IsEqualTo|}(node);", "var same = await Assert.That(node).IsEquivalentJsonTo(node);")]
    [Arguments("await {|JSONA002:Assert.That(JsonNode.DeepEquals(node, obj)).IsTrue()|};", "await Assert.That(node).IsEquivalentJsonTo(obj);")]
    [Arguments("await {|JSONA002:Assert.That(JsonNode.DeepEquals(node1: array, node2: obj)).IsTrue()|}.Because(\"they are the same\");", "await Assert.That(array).IsEquivalentJsonTo(obj).Because(\"they are the same\");")]
    [Arguments("var id = 5;\n        await {|JSONA002:Assert.That(JsonNode.DeepEquals(node, obj)).IsTrue()|}.Because($\"request {id:D2} echoes\");", "var id = 5;\n        await Assert.That(node).IsEquivalentJsonTo(obj).Because($\"request {id:D2} echoes\");")]
    [Arguments("await CheckAsync(\"it echoes\");\n        async Task CheckAsync(string reason) => await {|JSONA002:Assert.That(JsonNode.DeepEquals(node, obj)).IsTrue()|}.Because(reason);", "await CheckAsync(\"it echoes\");\n        async Task CheckAsync(string reason) => await Assert.That(node).IsEquivalentJsonTo(obj).Because(reason);")]
    [Arguments("await {|JSONA002:Assert.That(JsonNode.DeepEquals(node[\"a\"]!, obj[\"b\"]!)).IsTrue()|};", "await Assert.That(node[\"a\"]!).IsEquivalentJsonTo(obj[\"b\"]!);")]
    [Arguments("await {|JSONA002:Assert.That(JsonNode.DeepEquals(JsonNode.Parse(\"1\")!, (await Task.FromResult(node)))).IsTrue()|};", "await Assert.That(JsonNode.Parse(\"1\")!).IsEquivalentJsonTo((await Task.FromResult(node)));")]
    [Arguments("await {|JSONA002:Assert.That(JsonNode.DeepEquals(node[\"status\"], \"open\")).IsTrue()|};", "await Assert.That(node[\"status\"]).IsEquivalentJsonTo((JsonNode)\"open\");")]
    [Arguments("await {|JSONA002:Assert.That(JsonNode.DeepEquals(\"open\", text)).IsTrue()|};", "await Assert.That((JsonNode)\"open\").IsEquivalentJsonTo((JsonNode?)text);")]
    [Arguments("await {|JSONA002:Assert.That(JsonNode.DeepEquals(node[\"n\"], 5)).IsTrue()|};", "await Assert.That(node[\"n\"]).IsEquivalentJsonTo(5);")]
    [Arguments("await {|JSONA002:Assert.That(JsonNode.DeepEquals(node[\"n\"], text is null ? null : node)).IsTrue()|};", "await Assert.That(node[\"n\"]).IsEquivalentJsonTo(text is null ? null : node);")]
    [Arguments("await {|JSONA002:Assert.That(JsonNode.DeepEquals(node[$\"{DateTime.UnixEpoch:O}\"], JsonValue.Create(5))).IsTrue()|};", "await Assert.That(node[$\"{DateTime.UnixEpoch:O}\"]).IsEquivalentJsonTo(JsonValue.Create(5));")]
    [Arguments("await {|JSONA002:Assert.That(JsonNode.DeepEquals(node, node is JsonArray ? 5 : \"open\")).IsTrue()|};", "await Assert.That(node).IsEquivalentJsonTo(node is JsonArray ? 5 : \"open\");")]
    [Arguments("Task same = {|JSONA002:Assert.That(JsonNode.DeepEquals(node, node)).IsTrue()|}.AssertAsync();\n        await same;", "Task same = Assert.That(node).IsEquivalentJsonTo(node).AssertAsync();\n        await same;")]
    [Arguments("Func<Task> check = async () => await {|JSONA002:Assert.That(JsonNode.DeepEquals(node, node)).IsTrue()|};\n        await check();", "Func<Task> check = async () => await Assert.That(node).IsEquivalentJsonTo(node);\n        await check();")]
    [Arguments("await CheckAsync();\n        async Task CheckAsync() => await {|JSONA002:Assert.That(JsonNode.DeepEquals(node, node)).IsTrue()|};", "await CheckAsync();\n        async Task CheckAsync() => await Assert.That(node).IsEquivalentJsonTo(node);")]
    [Arguments("await {|JSONA002:Assert.That(JsonNode.DeepEquals(node, obj)).IsTrue()|}.Because($\"{nameof(node)} is {nameof(Tests)}\");", "await Assert.That(node).IsEquivalentJsonTo(obj).Because($\"{nameof(node)} is {nameof(Tests)}\");")]
    [Arguments("await Assert.That(async () => await {|JSONA002:Assert.That(JsonNode.DeepEquals(node, obj)).IsTrue()|}).ThrowsNothing();", "await Assert.That(async () => await Assert.That(node).IsEquivalentJsonTo(obj)).ThrowsNothing();")]
    [Arguments("await Task.Run(async () => await {|JSONA002:Assert.That(JsonNode.DeepEquals(node, obj)).IsTrue()|});", "await Task.Run(async () => await Assert.That(node).IsEquivalentJsonTo(obj));")]
    [Arguments("await {|JSONA002:Assert.That(JsonNode.DeepEquals(node, obj)).IsTrue()|}.AssertAsync().ConfigureAwait(false);", "await Assert.That(node).IsEquivalentJsonTo(obj).AssertAsync().ConfigureAwait(false);")]
    [Arguments("await (Assert.That(node).{|JSONA001:IsEqualTo|}(node));", "await (Assert.That(node).IsEquivalentJsonTo(node));")]
    [Arguments("_ = new List<IAssertion> { Assert.That(node).{|JSONA001:IsEqualTo|}(node), Assert.That(node).IsNotNull() };", "_ = new List<IAssertion> { Assert.That(node).IsEquivalentJsonTo(node), Assert.That(node).IsNotNull() };")]
    [Arguments("IAssertion same = Assert.That(document).{|JSONA001:IsEqualTo|}(document);\n        await same.AssertAsync();", "IAssertion same = Assert.That(document.RootElement).IsEquivalentJsonTo(document.RootElement);\n        await same.AssertAsync();")]
    [Arguments("await (Assert.That(node).{|JSONA001:IsEqualTo|}(node))?.Because(\"it echoes\")!;", "await (Assert.That(node).IsEquivalentJsonTo(node))?.Because(\"it echoes\")!;")]
    [Arguments("JsonNode same = (await Assert.That(node).{|JSONA001:IsEqualTo|}(node))!;\n        same.ToString();", "JsonNode same = (await Assert.That(node).IsEquivalentJsonTo(node))!;\n        same.ToString();")]
    [Arguments("await Checks.PollAsync(text is null ? async () => await {|JSONA002:Assert.That(JsonElement.DeepEquals(element, element)).IsTrue()|} : () => Task.CompletedTask);", "await Checks.PollAsync(text is null ? async () => await Assert.That(element).IsEquivalentJsonTo(element) : () => Task.CompletedTask);")]
    [Arguments("await (Assert.That(node).{|JSONA001:IsEqualTo|}(node)).Because(\"it echoes\");", "await (Assert.That(node).IsEquivalentJsonTo(node)).Because(\"it echoes\");")]
    [Arguments("await Assert.That(nodes).All().Satisfy(item => (item.{|JSONA001:IsEqualTo|}(node)));", "await Assert.That(nodes).All().Satisfy(item => (item.IsEquivalentJsonTo(node)));")]
    [Arguments("await Assert.That(node).{|JSONA001:IsEqualTo|}(node).And.IsNotNull();", "await Assert.That(node).IsEquivalentJsonTo(node).And.IsNotNull();")]
    [Arguments("await CheckAsync(async () => await {|JSONA002:Assert.That(JsonNode.DeepEquals(node, obj)).IsTrue()|});\n        static Task CheckAsync(Func<Task> check) => check();", "await CheckAsync(async () => await Assert.That(node).IsEquivalentJsonTo(obj));\n        static Task CheckAsync(Func<Task> check) => check();")]
    [Arguments("await Assert.That(obj).{|JSONA001:IsEquivalentTo|}(obj).Because(\"it echoes\").And.IsEquivalentJsonTo(\"{}\");", "await Assert.That(obj).IsEquivalentJsonTo(obj).Because(\"it echoes\").And.IsEquivalentJsonTo(\"{}\");")]
    [Arguments("string none = null;\n        await Assert.That(node).{|JSONA001:IsEqualTo|}(node);", "string none = null;\n        await Assert.That(node).IsEquivalentJsonTo(node);")]
    [Arguments(
        "await {|JSONA002:Assert.That(JsonNode.DeepEquals(node, obj)).IsTrue()|} // it echoes\n            .Because(\"it echoes\");",
        "await Assert.That(node).IsEquivalentJsonTo(obj) // it echoes\n            .Because(\"it echoes\");")]
    [Arguments(
        "await {|JSONA002:Assert.That(\n            // the request\n            JsonNode.DeepEquals(node, obj) /* both */).IsTrue()|};",
        "await Assert.That(\n            // the request\n            node /* both */).IsEquivalentJsonTo(obj);")]
    [Arguments(
        "await Assert.That(array).{|JSONA001:IsEquivalentTo|}(array, CollectionOrdering.Matching) // in order\n            .Because(\"it echoes\");",
        "await Assert.That(array).IsEquivalentJsonTo(array) // in order\n            .Because(\"it echoes\");")]
    public Task Fix_RewritesTheComparison(string statement, string fixedStatement, CancellationToken cancellationToken)
        => AnalyzerHarness.VerifyFixAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), Snippet(statement), Snippet(fixedStatement), cancellationToken);

    /// <summary>No fix where the assertion would not compile on the asserted value, with the options after it or for what its
    /// result is used for, where what comes after it, the call around it or the order of the arguments would mean something
    /// else, where the test can change a value between <c>DeepEquals</c> and the await, where a <c>JsonDocument</c> can be
    /// missing, nor where a comment would be lost.</summary>
    [Test]
    [Arguments("await Assert.That(noDocument).IsEqualTo(document);")]
    [Arguments("await Assert.That(document).IsEqualTo(noDocument);")]
    [Arguments("await Assert.That(Task.FromResult(node)).IsEqualTo(node);")]
    [Arguments("bool same = await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue();")]
    [Arguments("JsonDocument? same = await Assert.That(document).IsEqualTo(document);")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node is JsonArray ? 5 : \"open\", node)).IsTrue();")]
    [Arguments("var same = Assert.That(node).IsEqualTo(node);\n        await same;")]
    [Arguments("var check = () => Assert.That(node).IsEqualTo(node);\n        await check();")]
    [Arguments("await Task.Run<object?>(async () => await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue());")]
    [Arguments("Func<Task<bool>> check = async () => await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue();\n        await check();")]
    [Arguments("await Assert.That(maybe).IsEqualTo(element);")]
    [Arguments("await Assert.That(element).IsEquivalentTo(maybe);")]
    [Arguments("await Assert.That(() => document).IsEquivalentTo(document);")]
    [Arguments("await Assert.That(node).IsEquivalentTo(node).IgnoringMember(\"Options\");")]
    [Arguments("await Assert.That(array).IsEquivalentTo(array, /* in order */ CollectionOrdering.Matching);")]
    [Arguments("await Assert.That(array).IsEquivalentTo(\n            array, // the request\n            CollectionOrdering.Matching);")]
    [Arguments("await Assert.That(nodes).All().Satisfy(item => item.IsEquivalentTo(node).IgnoringMember(\"Options\"));")]
    [Arguments("await CheckAsync(item => item.IsEqualTo(node));\n        async Task CheckAsync(Func<IAssertionSource<JsonNode>, TUnit.Assertions.Conditions.EqualsAssertion<JsonNode>> check) => await check(Assert.That(node));")]
    [Arguments("await AssertionExtensions.IsEquivalentTo(Assert.That(node), node);")]
    [Arguments("await Assert.That(node)?.IsEquivalentTo(node)!;")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node, /* the request */ node)).IsTrue();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue(/* same */);")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node2: obj, node1: array)).IsTrue();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node2: node[\"a\"], node1: obj)).IsTrue();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue().And.IsEqualTo(true);")]
    [Arguments("await (Assert.That(JsonNode.DeepEquals(node, node)).IsTrue()).Because(\"it echoes\").Or.IsEqualTo(true);")]
    [Arguments("object same = await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue();\n        same.ToString();")]
    [Arguments("await Assert.That(document).IsEqualTo(document).And.IsNotNull();")]
    [Arguments("await Assert.That(document).IsEqualTo(document).And.IsSameReferenceAs(document);")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue().And.IsTypeOf<bool>();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node, both)).IsTrue();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(both, node)).IsTrue();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(obj, node)).IsTrue().Because(Reason());\n        string Reason() => obj.Remove(\"a\").ToString();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(obj, node)).IsTrue().Because($\"it echoes: {obj.Remove(\"a\")}\");")]
    [Arguments("var id = new object();\n        await Assert.That(JsonNode.DeepEquals(obj, node)).IsTrue().Because($\"request {id} echoes\");")]
    [Arguments("var day = DateTime.UnixEpoch;\n        await Assert.That(JsonNode.DeepEquals(obj, node)).IsTrue().Because($\"the request of {day} echoes\");")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node[\"at\"], DateTimeOffset.UnixEpoch)).IsTrue();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node[\"at\"], (DateTime?)DateTime.UnixEpoch)).IsTrue();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node[\"at\"], (JsonNode)DateTimeOffset.UnixEpoch)).IsTrue();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals((JsonNode)DateTime.UnixEpoch, node[\"at\"])).IsTrue();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node[\"at\"], text is null ? DateTime.UnixEpoch : 5)).IsTrue();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node[\"at\"], JsonValue.Create(DateTime.UnixEpoch))).IsTrue();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node, new JsonObject { [\"at\"] = DateTimeOffset.UnixEpoch })).IsTrue();")]
    [Arguments("await Assert.That(async () => await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue()).IsEqualTo(true);")]
    [Arguments("await RetryAsync(async () => await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue());")]
    [Arguments("await ReadAsync(async () => await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue());")]
    [Arguments("await ReadNodeAsync(async () => await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue());")]
    [Arguments("await CheckAsync(async () => await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue());\n        static async Task CheckAsync<T>(Func<Task<T>> check) => await Assert.That((object?)await check()).IsEqualTo(true);")]
    [Arguments("await CheckAsync(async () => await Assert.That(document).IsEqualTo(document));\n        static async Task CheckAsync<T>(Func<Task<T>> check) => await Assert.That((object?)await check()).IsTypeOf<JsonDocument>();")]
    [Arguments("await Assert.That(async () => await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue()).ThrowsNothing().And.IsEqualTo(true);")]
    [Arguments("var same = await Assert.That(async () => await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue()).ThrowsNothing();")]
    [Arguments("object? same = await Assert.That(async () => await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue()).ThrowsNothing();\n        _ = same;")]
    [Arguments("var reason = both;\n        await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue().Because(reason);")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue().Audited();")]
    [Arguments("IAssertion same = Assert.That(JsonNode.DeepEquals(obj, node)).IsTrue();\n        await same.AssertAsync();")]
    [Arguments("await Checks.PollAsync(async () => await Assert.That(JsonElement.DeepEquals(element, element)).IsTrue());")]
    [Arguments("await Checks.PollAsync(async () => await Assert.That(document).IsEqualTo(document));")]
    [Arguments("await Checks.PollAsync((async () => await Assert.That(JsonElement.DeepEquals(element, element)).IsTrue()));")]
    [Arguments("await Checks.PollAsync(text is null ? async () => await Assert.That(JsonElement.DeepEquals(element, element)).IsTrue() : null!);")]
    [Arguments("await Assert.That(node).IsEqualTo</* the request */ JsonNode>(node);")]
    [Arguments("const CollectionOrdering any = CollectionOrdering.Any;\n        await Assert.That(array).IsEquivalentTo(array, any);")]
    [Arguments("await Assert.That(array).IsEquivalentTo(array).And.Contains(node);")]
    [Arguments("await Assert.That(array).IsEquivalentTo(array).And.IsNotNull();")]
    [Arguments("await (Assert.That(array).IsEquivalentTo(array))?.And.Contains(node)!;")]
    [Arguments("await Assert.That(array).IsEquivalentTo(array).Because(\"it echoes\").Or.IsNotNull().And.Contains(node);")]
    public async Task Fix_IsNotOffered(string statement, CancellationToken cancellationToken)
    {
        var source = Snippet(statement);
        var diagnostics = await AnalyzerHarness.DiagnosticsAsync(new JsonComparisonAnalyzer(), source, cancellationToken);

        await Assert.That(diagnostics).HasSingleItem();
        await Assert.That(await AnalyzerHarness.FixTitlesAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), source, cancellationToken)).IsEmpty();
    }

    /// <summary>No fix is offered where the new call would be an assertion of the test with the same name: it can compare
    /// something else. One on another type does not get the call.</summary>
    /// <param name="statement">The assertion.</param>
    /// <param name="type">The type that the assertion of the test is on.</param>
    /// <param name="fixes">How many fixes there are.</param>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    [Arguments("await Assert.That(node).IsEqualTo(node);", "JsonNode", 0)]
    [Arguments("await Assert.That(document).IsEqualTo(document);", "JsonElement", 0)]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue();", "JsonNode", 0)]
    [Arguments("await Assert.That(node).IsEqualTo(node);", "JsonElement", 1)]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue();", "JsonElement", 1)]
    public async Task Fix_AssertionOfTheTestWithTheSameName_IsNotUsed(string statement, string type, int fixes, CancellationToken cancellationToken)
    {
        var source = Snippet(statement) + $$"""


            public static class OwnAssertions
            {
                public static Assertion<{{type}}> IsEquivalentJsonTo(this IAssertionSource<{{type}}> source, {{type}}? expected) => throw new NotSupportedException();
            }
            """;
        var (errors, diagnostics, _) = await AnalyzerHarness.AnalyzeAsync(new JsonComparisonAnalyzer(), source, cancellationToken);

        await Assert.That(errors).IsEmpty();
        await Assert.That(diagnostics).HasSingleItem();
        await Assert.That(await AnalyzerHarness.FixTitlesAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), source, cancellationToken)).Count().IsEqualTo(fixes);
    }

    /// <summary>No fix is offered where the new assertion would make the code around it call another member of the test: a
    /// constructor, an <c>Add</c>, an extension method or a conversion with an overload for the new type. With one member there
    /// is a fix.</summary>
    /// <param name="statement">The code around the assertion.</param>
    /// <param name="overload">The overload for the new type.</param>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    [Arguments("_ = new Poll(async () => await Assert.That(JsonElement.DeepEquals(element, element)).IsTrue());", "partial class Poll { public Poll(Func<Task<JsonElement>> read) : this(() => (Task)read()) { } }")]
    [Arguments("Poll poll = new(async () => await Assert.That(document).IsEqualTo(document));\n        _ = poll;", "partial class Poll { public Poll(Func<Task<JsonElement>> read) : this(() => (Task)read()) { } }")]
    [Arguments("_ = new Poll { async () => await Assert.That(JsonElement.DeepEquals(element, element)).IsTrue() };", "partial class Poll { public void Add(Func<Task<JsonElement>> read) => Add(() => (Task)read()); }")]
    [Arguments("_ = new Poll { { async () => await Assert.That(JsonElement.DeepEquals(element, element)).IsTrue(), 3 } };", "partial class Poll { public void Add(Func<Task<JsonElement>> read, int times) => Add(() => (Task)read(), times); }")]
    [Arguments("}\n\n    class ElementPoll(JsonElement value) : Poll(async () => await Assert.That(JsonElement.DeepEquals(value, value)).IsTrue())\n    {", "partial class Poll { public Poll(Func<Task<JsonElement>> read) : this(() => (Task)read()) { } }")]
    [Arguments("}\n\n    class ElementPoll : Poll\n    {\n        public ElementPoll(JsonElement value) : base(async () => await Assert.That(JsonElement.DeepEquals(value, value)).IsTrue()) { }", "partial class Poll { public Poll(Func<Task<JsonElement>> read) : this(() => (Task)read()) { } }")]
    [Arguments("await (Assert.That(node).IsEqualTo(node))?.Logged()!;", "static partial class Log { public static TUnit.Assertions.Conditions.EqualsAssertion<T> Logged<T>(this TUnit.Assertions.Conditions.EqualsAssertion<T> assertion) => assertion; }")]
    [Arguments("await Assert.That(node).IsEqualTo(node).Logged().And.IsNotNull();", "static partial class Log { public static TUnit.Assertions.Conditions.EqualsAssertion<T> Logged<T>(this TUnit.Assertions.Conditions.EqualsAssertion<T> assertion) => assertion; }")]
    [Arguments("CheckList checks = [async () => await Assert.That(JsonElement.DeepEquals(element, element)).IsTrue()];\n        _ = checks;", "partial class CheckList { public void Add(Func<Task<JsonElement>> read) => Add(() => (Task)read()); }")]
    [Arguments("CheckList checks = [async () => await Assert.That(JsonElement.DeepEquals(element, element)).IsTrue()];\n        _ = checks;", "static class CheckListExtensions { public static void Add(this CheckList checks, Func<Task<JsonElement>> read) => checks.Add(() => (Task)read()); }")]
    [Arguments("await RunAsync(async () => await Assert.That(JsonElement.DeepEquals(element, element)).IsTrue());\n        static Task RunAsync(params CheckList checks) => checks[0]();", "partial class CheckList { public void Add(Func<Task<JsonElement>> read) => Add(() => (Task)read()); }")]
    [Arguments("Audit audit = Assert.That(node).IsEqualTo(node);\n        _ = audit;", "partial class Audit { public static implicit operator Audit(TUnit.Assertions.Conditions.EqualsAssertion<JsonNode> assertion) => new(); }")]
    [Arguments("Audit audit = text is null ? Assert.That(node).IsEqualTo(node) : new Audit();\n        _ = audit;", "partial class Audit { public static implicit operator Audit(TUnit.Assertions.Conditions.EqualsAssertion<JsonNode> assertion) => new(); }")]
    public async Task Fix_AnotherMemberOfTheTestWouldBeCalled_IsNotOffered(string statement, string overload, CancellationToken cancellationToken)
    {
        var source = Snippet(statement) + """


            public partial class Poll : List<int>
            {
                public Poll() { }

                public Poll(Func<Task> check) => Add(check);

                public void Add(Func<Task> check) => Add(check, 1);

                public void Add(Func<Task> check, int times) => _ = check;
            }

            public partial class CheckList : List<Func<Task>>;

            public partial class Audit
            {
                public static implicit operator Audit(Assertion<JsonNode> assertion) => new();
            }

            public static partial class Log
            {
                public static Assertion<T> Logged<T>(this Assertion<T> assertion) => assertion;
            }

            """;

        await Assert.That(await FixesAsync(source)).IsEqualTo(1);
        await Assert.That(await FixesAsync(source + "public " + overload)).IsEqualTo(0);

        async Task<int> FixesAsync(string text)
        {
            var (errors, diagnostics, _) = await AnalyzerHarness.AnalyzeAsync(new JsonComparisonAnalyzer(), text, cancellationToken);
            await Assert.That(errors).IsEmpty();
            await Assert.That(diagnostics).HasSingleItem();
            return (await AnalyzerHarness.FixTitlesAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), text, cancellationToken)).Count;
        }
    }

    /// <summary>In code without nullable annotations the compiler does not say whether a <c>JsonDocument</c> can be
    /// <see langword="null"/>; one that is read with <c>?.</c> gets no fix, as reading its root element could throw.</summary>
    /// <param name="statement">The assertion.</param>
    /// <param name="fixes">How many fixes there are.</param>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    [Arguments("await Assert.That(document).IsEqualTo(document);", 1)]
    [Arguments("await Assert.That(Tuple.Create(document)?.Item1).IsEqualTo(document);", 0)]
    [Arguments("await Assert.That(document).IsEqualTo((Tuple.Create(document)?.Item1));", 0)]
    [Arguments("await Assert.That(Tuple.Create(node)?.Item1).IsEqualTo(node);", 1)]
    public async Task Fix_WithoutNullableAnnotations_NeedsADocument(string statement, int fixes, CancellationToken cancellationToken)
    {
        var source = "#nullable disable\n" + Snippet(statement);
        var diagnostics = await AnalyzerHarness.DiagnosticsAsync(new JsonComparisonAnalyzer(), source, cancellationToken);

        await Assert.That(diagnostics).HasSingleItem();
        await Assert.That(await AnalyzerHarness.FixTitlesAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), source, cancellationToken)).Count().IsEqualTo(fixes);
    }

    /// <summary>No fix is offered next to a call that does not compile, not even when the call would compile with it: the
    /// call reads the value of the lambda.</summary>
    [Test]
    [Arguments("await ReadPropertiesAsync(async () => await Assert.That(JsonNode.DeepEquals(obj, node)).IsTrue());")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue().Missing();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue().Missing(1);")]
    [Arguments("await Assert.That(array).IsEqualTo(array).And.IsNotEmpty();")]
    public async Task Fix_CallThatDoesNotCompile_IsNotOffered(string statement, CancellationToken cancellationToken)
    {
        var source = Snippet(statement);
        var (errors, diagnostics, _) = await AnalyzerHarness.AnalyzeAsync(new JsonComparisonAnalyzer(), source, cancellationToken);

        await Assert.That(errors).IsNotEmpty();
        await Assert.That(diagnostics).HasSingleItem();
        await Assert.That(await AnalyzerHarness.FixTitlesAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), source, cancellationToken)).IsEmpty();
    }

    /// <summary>A fix is offered in a test that is still being written: an error of the compiler that is there now is no new
    /// one, wherever in the file it is reported.</summary>
    /// <param name="end">What the file ends with after the comparison.</param>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    [Arguments("")]
    [Arguments("\n")]
    [Arguments("\n    }\n")]
    [Arguments("\n        Missing();\n    }\n}\n")]
    [Arguments("\n        Missing(\n    }\n}\n")]
    [Arguments("\n    }}\n}\n")]
    public async Task Fix_UnfinishedFile_IsOffered(string end, CancellationToken cancellationToken)
    {
        const string Comparison = "await Assert.That(node).IsEqualTo(node);";
        var source = Snippet(Comparison);
        source = source[..(source.IndexOf(Comparison, StringComparison.Ordinal) + Comparison.Length)] + end;

        await Assert.That((await AnalyzerHarness.AnalyzeAsync(new JsonComparisonAnalyzer(), source, cancellationToken)).Errors).IsNotEmpty();
        await Assert.That(await AnalyzerHarness.FixTitlesAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), source, cancellationToken)).HasSingleItem();
    }

    /// <summary>A fix-all changes what has a fix and leaves the rest.</summary>
    [Test]
    public async Task FixAll_LeavesWhatHasNoFix(CancellationToken cancellationToken)
    {
        var source = Snippet("await Assert.That(maybe).IsEqualTo(element);\n        await Assert.That(node).IsEqualTo(node);");
        var expected = Snippet("await Assert.That(maybe).IsEqualTo(element);\n        await Assert.That(node).IsEquivalentJsonTo(node);");

        await Assert.That(await AnalyzerHarness.FixAllAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), source, cancellationToken)).IsEqualTo(expected);
    }

    /// <summary>A fix-all leaves a comparison when a fix before it and its own would together make a call around both go to
    /// another overload.</summary>
    [Test]
    public async Task FixAll_ChecksEachFixWithTheOnesBefore(CancellationToken cancellationToken)
    {
        const string Check = "async () => await Assert.That(JsonElement.DeepEquals(element, element)).IsTrue()";
        const string Fixed = "async () => await Assert.That(element).IsEquivalentJsonTo(element)";
        var source = Snippet($"await Checks.PollBothAsync({Check}, {Check});");
        var expected = Snippet($"await Checks.PollBothAsync({Fixed}, {Check});");

        await Assert.That(await AnalyzerHarness.FixAllAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), source, cancellationToken)).IsEqualTo(expected);
    }

    /// <summary>A fix-all changes both comparisons of one chain, also when the <c>And</c> between them is another one of TUnit
    /// after the fix.</summary>
    /// <param name="first">The first comparison.</param>
    /// <param name="second">The second comparison.</param>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    [Arguments("IsEqualTo(array)", "IsEquivalentTo(array, CollectionOrdering.Matching)")]
    [Arguments("IsEquivalentTo(array, CollectionOrdering.Matching)", "IsEqualTo(array)")]
    public async Task FixAll_ChangesAWholeChain(string first, string second, CancellationToken cancellationToken)
    {
        var source = Snippet($"await Assert.That(array).{first}.And.{second};");
        var expected = Snippet("await Assert.That(array).IsEquivalentJsonTo(array).And.IsEquivalentJsonTo(array);");

        await Assert.That(await AnalyzerHarness.FixAllAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), source, cancellationToken)).IsEqualTo(expected);
    }

    /// <summary>A fix-all changes every comparison of a chain, also when the later one has a fix only once the first is
    /// changed.</summary>
    /// <param name="chain">The comparisons.</param>
    /// <param name="fixedChain">The comparisons after the fix-all.</param>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    [Arguments("node).IsEqualTo(obj).And.IsEqualTo(array).And.IsEqualTo(node)", "node).IsEquivalentJsonTo(obj).And.IsEquivalentJsonTo(array).And.IsEquivalentJsonTo(node)")]
    [Arguments("node).IsEqualTo(element).And.IsEqualTo(document)", "node).IsEquivalentJsonTo(element).And.IsEquivalentJsonTo(document.RootElement)")]
    [Arguments("obj).IsEqualTo(node).And.IsEqualTo(obj)", "obj).IsEquivalentJsonTo(node).And.IsEquivalentJsonTo(obj)")]
    public async Task FixAll_ChangesAChainFromItsStart(string chain, string fixedChain, CancellationToken cancellationToken)
    {
        var source = Snippet($"await Assert.That({chain};\n        await Assert.That(node).IsEqualTo(node);\n        await Assert.That({chain};");
        var expected = Snippet($"await Assert.That({fixedChain};\n        await Assert.That(node).IsEquivalentJsonTo(node);\n        await Assert.That({fixedChain};");

        await Assert.That(await AnalyzerHarness.FixAllAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), source, cancellationToken)).IsEqualTo(expected);
    }

    /// <summary>A fix-all changes a chain in which every comparison but the last has a fix only once the next one is
    /// changed.</summary>
    [Test]
    public async Task FixAll_ChangesAChainFromItsEnd(CancellationToken cancellationToken)
    {
        const string Rest = "\n        Assertion<JsonNode> kept = Assert.That(node).IsEqualTo<JsonNode?>(node);\n        await kept;";
        var source = Snippet($"JsonValue value = JsonValue.Create(1);\n        await Assert.That(value).IsEqualTo(obj).And.IsEqualTo(value).And.IsEqualTo(value);{Rest}");
        var expected = Snippet($"JsonValue value = JsonValue.Create(1);\n        await Assert.That(value).IsEquivalentJsonTo(obj).And.IsEquivalentJsonTo(value).And.IsEquivalentJsonTo(value);{Rest.Replace("IsEqualTo<JsonNode?>", "IsEquivalentJsonTo", StringComparison.Ordinal)}");

        await Assert.That(await AnalyzerHarness.FixAllAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), source, cancellationToken)).IsEqualTo(expected);
    }

    /// <summary>A fix-all leaves a comparison whose fix adds a warning in the same statement in which another fix takes the same
    /// warning away.</summary>
    [Test]
    public async Task FixAll_WarningThatMovesInAStatement_IsNew(CancellationToken cancellationToken)
    {
        const string Start = "(Assertion<JsonNode> first, Assertion<JsonNode?> second) = (Assert.That(node).";
        const string End = ", Assert.That(node).IsEqualTo<JsonNode?>(node));\n        await first;\n        await second;";
        var source = Snippet($"{Start}IsEqualTo<JsonNode?>(node){End}");
        var expected = Snippet($"{Start}IsEquivalentJsonTo(node){End}");

        await Assert.That(await AnalyzerHarness.FixAllAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), source, cancellationToken)).IsEqualTo(expected);
    }

    /// <summary>A fix-all leaves a comparison whose fix adds a warning, also when another fix takes the same warning away.</summary>
    [Test]
    public async Task FixAll_WarningThatMovesToAnotherStatement_IsNew(CancellationToken cancellationToken)
    {
        const string First = "Assertion<JsonNode> first = Assert.That(node).";
        const string Second = "Assertion<JsonNode?> second = Assert.That(node).IsEqualTo<JsonNode?>(node);\n        await first;\n        await second;";
        var source = Snippet($"{First}IsEqualTo<JsonNode?>(node);\n        {Second}");
        var expected = Snippet($"{First}IsEquivalentJsonTo(node);\n        {Second}");

        await Assert.That(await AnalyzerHarness.FixAllAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), source, cancellationToken)).IsEqualTo(expected);
    }

    /// <summary>A fix-all changes the comparisons of a whole file: of methods, fields, and the arguments of a base class whose
    /// own members have some too.</summary>
    [Test]
    public async Task FixAll_ChangesTheWholeFile(CancellationToken cancellationToken)
    {
        const string Compared = "Assert.That(node).IsEqualTo(node)";
        const string Fixed = "Assert.That(node).IsEquivalentJsonTo(node)";
        var source = Snippet($$"""
            await {{Compared}};
                    bool same = await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue();
                    await {{Compared}};
                }

                private readonly Func<JsonNode, Task> check = async node => await {{Compared}};

                private sealed class Echo(JsonNode node) : Lazy<Func<Task>>(() => async () => await {{Compared}})
                {
                    public async Task CheckAsync(JsonNode node) => await {{Compared}};
                }

                private static async Task CheckAsync(JsonNode node)
                {
                    await {{Compared}};
            """);

        await Assert.That(await AnalyzerHarness.FixAllAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), source, cancellationToken))
            .IsEqualTo(source.Replace(Compared, Fixed, StringComparison.Ordinal));
    }

    /// <summary>A fix in top-level statements looks at the whole file, as each statement is a declaration of its own.</summary>
    /// <param name="ordering">The ordering of the comparison.</param>
    /// <param name="fixes">How many fixes there are: none that leaves a constant that nothing uses.</param>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    [Arguments("any", 0)]
    [Arguments("CollectionOrdering.Any", 1)]
    public async Task Fix_TopLevelStatements_AddsNoWarning(string ordering, int fixes, CancellationToken cancellationToken)
    {
        var source = AnalyzerHarness.Usings + $$"""
            const CollectionOrdering any = CollectionOrdering.Any;
            var array = new JsonArray();
            await Assert.That(array).IsEquivalentTo(array, {{ordering}});
            """;

        await Assert.That(await AnalyzerHarness.DiagnosticsAsync(new JsonComparisonAnalyzer(), source, cancellationToken)).HasSingleItem();
        await Assert.That(await AnalyzerHarness.FixTitlesAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), source, cancellationToken)).Count().IsEqualTo(fixes);
    }

    /// <summary>A fix-all changes an assertion inside an argument of <c>DeepEquals</c> too, in either argument.</summary>
    /// <param name="actual">The first argument.</param>
    /// <param name="expected">The second argument.</param>
    /// <param name="cancellationToken">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    [Arguments("await Assert.That(node).IsEqualTo(obj)", "node")]
    [Arguments("node", "await Assert.That(node).IsEqualTo(obj)")]
    public async Task FixAll_ChangesAnAssertionInsideAnArgument(string actual, string expected, CancellationToken cancellationToken)
    {
        var source = Snippet($"await Assert.That(JsonNode.DeepEquals({actual}, {expected})).IsTrue();");
        var fixedSource = Snippet($"await Assert.That({Fixed(actual)}).IsEquivalentJsonTo({Fixed(expected)});");

        await Assert.That(await AnalyzerHarness.FixAllAsync(new JsonComparisonAnalyzer(), new IsEquivalentJsonToCodeFixProvider(), source, cancellationToken)).IsEqualTo(fixedSource);

        static string Fixed(string argument) => argument.Replace("IsEqualTo", "IsEquivalentJsonTo", StringComparison.Ordinal);
    }

    /// <summary>The messages say what the assertion does.</summary>
    [Test]
    [Arguments("await Assert.That(node).IsEqualTo(node);", "Use IsEquivalentJsonTo: it compares the JSON content and shows the path of the first difference")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node, node)).IsTrue();", "Use IsEquivalentJsonTo instead of DeepEquals: its failure shows the path of the first difference")]
    public async Task Message_SaysWhatTheAssertionDoes(string statement, string message, CancellationToken cancellationToken)
    {
        var diagnostics = await AnalyzerHarness.DiagnosticsAsync(new JsonComparisonAnalyzer(), Snippet(statement), cancellationToken);

        await Assert.That(diagnostics.Single().GetMessage(CultureInfo.InvariantCulture)).IsEqualTo(message);
    }

    /// <summary>A project without the package, or without System.Text.Json, gets no diagnostic: it cannot call the
    /// assertion.</summary>
    [Test]
    [Arguments("JsonAssertions")]
    [Arguments("System.Text.Json")]
    public Task WithoutTheAssemblies_NothingIsReported(string assembly, CancellationToken cancellationToken)
        => AnalyzerHarness.VerifyAsync(
            new JsonComparisonAnalyzer(),
            ["""
             using System.Threading.Tasks;
             using TUnit.Assertions;
             using TUnit.Assertions.Extensions;

             public class Tests
             {
                 public async Task Test() => await Assert.That(1).IsEqualTo(1);
             }
             """],
            file => !file.StartsWith(assembly, StringComparison.Ordinal),
            cancellationToken);

    /// <summary>The analyzer refuses a missing context.</summary>
    [Test]
    public async Task Initialize_NullContext_Throws(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await Assert.That(static () => new JsonComparisonAnalyzer().Initialize(null!)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>Code that is still being written does not make the analyzer throw.</summary>
    [Test]
    [Arguments("await Assert.That(node).IsEquivalentTo();")]
    [Arguments("await Assert.That(node).IsEquivalentTo(;")]
    [Arguments("await Assert.That().IsTrue();")]
    [Arguments("await Assert.That(JsonNode.DeepEquals(node)).IsTrue();")]
    [Arguments("await Assert.That(missing).IsEqualTo(missing);")]
    [Arguments("await missing.IsEqualTo(node);")]
    public async Task UnfinishedCode_DoesNotThrow(string statement, CancellationToken cancellationToken)
    {
        var (errors, _, exceptions) = await AnalyzerHarness.AnalyzeAsync(new JsonComparisonAnalyzer(), Snippet(statement), cancellationToken);

        await Assert.That(errors).IsNotEmpty();
        await Assert.That(exceptions).IsEmpty();
    }
}
