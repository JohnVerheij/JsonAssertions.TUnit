using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace JsonAssertions.TUnit.Tests;

/// <summary><c>GetJsonElementWhere</c> on a JSON <see cref="string"/> and a <see cref="JsonElement"/>.</summary>
[Category("Smoke")]
[Timeout(5_000)]
internal sealed class GetJsonElementWhereTests
{
    private const string Entries = """
        {"entries":[
          {"name":"eventbus","port":5672},
          {"name":"fizyr-pick-0","port":8080},
          {"name":"fizyr-pick-0","port":9090}
        ]}
        """;

    [Test]
    public async Task GetJsonElementWhere_ReturnsFirstMatch(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var match = Entries.GetJsonElementWhere("entries", "name", "fizyr-pick-0");
        await Assert.That(match.GetJsonValue<int>("port")).IsEqualTo(8080);
    }

    [Test]
    public async Task GetJsonElementWhere_NestedPropertyPath(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var json = """{"rows":[{"meta":{"id":"x"}},{"meta":{"id":"y"}}]}""";
        var row = json.GetJsonElementWhere("rows", "meta.id", "y");
        await Assert.That(row.GetJsonString("meta.id")).IsEqualTo("y");
    }

    [Test]
    public async Task GetJsonElementWhere_JsonElementReceiver(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        using var document = JsonDocument.Parse(Entries);
        var match = document.RootElement.GetJsonElementWhere("entries", "name", "eventbus");
        await Assert.That(match.GetJsonValue<int>("port")).IsEqualTo(5672);
    }

    [Test]
    public async Task GetJsonElementWhere_EmptyArray_ThrowsWithEmptyListing(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var ex = Assert.Throws<JsonExtractionException>(() => """{"entries":[]}""".GetJsonElementWhere("entries", "name", "x"));
        await Assert.That(ex.Message).Contains("entries[*].name: []", StringComparison.Ordinal);
    }

    [Test]
    public async Task GetJsonElementWhere_NoMatch_ListsValuesAndMissing(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var json = """{"entries":[{"name":"eventbus"},{"port":1}]}""";
        var ex = Assert.Throws<JsonExtractionException>(() => json.GetJsonElementWhere("entries", "name", "fizyr-pick-0"));
        await Assert.That(ex.Message).Contains("entries[*].name: [\"eventbus\", \"<missing>\"]", StringComparison.Ordinal);
        await Assert.That(ex.Message).Contains("fizyr-pick-0", StringComparison.Ordinal);
    }

    [Test]
    public async Task GetJsonElementWhere_ArrayPathNotFound_UsesGetMessageStyle(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var ex = Assert.Throws<JsonExtractionException>(() => """{"a":1}""".GetJsonElementWhere("entries", "name", "x"));
        await Assert.That(ex.Message).Contains("No JSON property at path 'entries'", StringComparison.Ordinal);
    }

    [Test]
    public async Task GetJsonElementWhere_NotArray_UsesGetMessageStyle(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var ex = Assert.Throws<JsonExtractionException>(() => """{"entries":{}}""".GetJsonElementWhere("entries", "name", "x"));
        await Assert.That(ex.Message).Contains("which is not an array", StringComparison.Ordinal);
    }

    [Test]
    public async Task GetJsonElementWhere_MalformedPath_ThrowsArgumentException(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Assert.That(() => Entries.GetJsonElementWhere("entries[*]", "name", "x")).Throws<ArgumentException>();
    }

    [Test]
    public async Task GetJsonElementWhere_MalformedPropertyPath_ThrowsBeforeEmptyArray(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Assert.That(() => """{"entries":[]}""".GetJsonElementWhere("entries", "a..b", "x")).Throws<ArgumentException>();
        var ex = Assert.Throws<JsonExtractionException>(() => """{"entries":[]}""".GetJsonElementWhere("entries", "name", "x"));
        await Assert.That(ex.Message).Contains("entries[*].name", StringComparison.Ordinal);
    }

    [Test]
    public async Task GetJsonElementWhere_MalformedArrayPath_OnDefaultElement_ThrowsArgumentException(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Assert.That(() => default(JsonElement).GetJsonElementWhere("a..b", "name", "x")).Throws<ArgumentException>();
        await Assert.That(() => default(JsonElement).GetJsonElementWhere("items[*]", "name", "x")).Throws<ArgumentException>();
        await Assert.That(() => default(JsonElement).GetJsonElementWhere("items", "name", "x")).Throws<JsonExtractionException>();
    }

    [Test]
    public async Task GetJsonElementWhere_NoMatch_ListsNumericAndBooleanValues(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var ints = """{"items":[{"port":5672},{"port":8080}]}""";
        var intEx = Assert.Throws<JsonExtractionException>(() => ints.GetJsonElementWhere("items", "port", 9090));
        await Assert.That(intEx.Message).Contains("9090", StringComparison.Ordinal);
        await Assert.That(intEx.Message).Contains("[5672, 8080]", StringComparison.Ordinal);

        var bools = """{"items":[{"on":true}]}""";
        var boolEx = Assert.Throws<JsonExtractionException>(() => bools.GetJsonElementWhere("items", "on", false));
        await Assert.That(boolEx.Message).Contains("false", StringComparison.Ordinal);
        await Assert.That(boolEx.Message).Contains("[true]", StringComparison.Ordinal);

        var boolOther = """{"items":[{"on":false}]}""";
        var trueEx = Assert.Throws<JsonExtractionException>(() => boolOther.GetJsonElementWhere("items", "on", true));
        await Assert.That(trueEx.Message).Contains("equals true", StringComparison.Ordinal);
    }

    [Test]
    public async Task GetJsonElementWhere_NoMatch_QuotesObjectPropertyValues(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var json = """{"items":[{"meta":{"id":1}}]}""";
        var ex = Assert.Throws<JsonExtractionException>(() => json.GetJsonElementWhere("items", "meta", "needle"));
        await Assert.That(ex.Message).Contains("\"{\\\"id\\\":1}\"", StringComparison.Ordinal);
    }
}
