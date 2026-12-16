using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace JsonAssertions.TUnit.Tests;

/// <summary>Non-throwing <c>TryGetJsonValue</c> and <c>TryGetJsonElement</c> on a JSON <see cref="string"/> and a
/// <see cref="JsonElement"/>.</summary>
[Category("Smoke")]
[Timeout(5_000)]
internal sealed class TryGetJsonExtractionTests
{
    [Test]
    public async Task TryGetJsonValue_Succeeds_OnStringAndElement(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        const string Json = """{"id":7,"name":"alpha"}""";

        await Assert.That(Json.TryGetJsonValue("id", out int id)).IsTrue();
        await Assert.That(id).IsEqualTo(7);
        await Assert.That(Json.TryGetJsonValue<int>("name", out _)).IsFalse();
        await Assert.That(Json.GetJsonString("name")).IsEqualTo("alpha");

        using var document = JsonDocument.Parse(Json);
        await Assert.That(document.RootElement.TryGetJsonValue("id", out int fromElement)).IsTrue();
        await Assert.That(fromElement).IsEqualTo(7);
    }

    [Test]
    public async Task TryGetJsonValue_ReturnsFalse_WhenPathMissingOrUnparseable(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Assert.That("""{"a":1}""".TryGetJsonValue("a.b", out int _)).IsFalse();
        await Assert.That("""{"id":"x"}""".TryGetJsonValue("id", out int _)).IsFalse();
        await Assert.That("""{"obj":{"k":1}}""".TryGetJsonValue("obj", out int _)).IsFalse();
    }

    [Test]
    public async Task JsonNull_IsNoValueOfAnyType_ButIsAnElement(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        const string Json = """{"name":null}""";

        await Assert.That(Json.TryGetJsonValue<string>("name", out var text)).IsFalse();
        await Assert.That(text).IsNull();
        await Assert.That(Json.TryGetJsonValue("name", out int _)).IsFalse();

        await Assert.That(Json.TryGetJsonElement("name", out var element)).IsTrue();
        await Assert.That(element.ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(Json.TryGetJsonElement("missing", out _)).IsFalse();

        using var document = JsonDocument.Parse(Json);
        await Assert.That(document.RootElement.TryGetJsonValue<string>("name", out _)).IsFalse();
        await Assert.That(document.RootElement.TryGetJsonElement("name", out _)).IsTrue();
    }

    [Test]
    public async Task TryGetJsonElement_ReturnsFalse_OnDefaultElementAndMissingPath(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Assert.That(default(JsonElement).TryGetJsonElement("a", out _)).IsFalse();
        await Assert.That("""{"a":1}""".TryGetJsonElement("b", out _)).IsFalse();
    }

    [Test]
    public async Task TryGet_OnDefaultElement_StillThrow_WhenPathIsInvalid(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Assert.That(() => default(JsonElement).TryGetJsonValue("a..b", out int _)).Throws<ArgumentException>();
        await Assert.That(() => default(JsonElement).TryGetJsonElement("items[*]", out _)).Throws<ArgumentException>();
        await Assert.That(default(JsonElement).TryGetJsonValue("any", out int _)).IsFalse();
        await Assert.That(default(JsonElement).TryGetJsonElement("any", out _)).IsFalse();
    }

    [Test]
    public async Task TryGetJsonValue_LeavesOutDefault_WhenValueDoesNotParse(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        const string Json = """{"id":"not-a-number"}""";
        var found = Json.TryGetJsonValue("id", out int id);
        await Assert.That(found).IsFalse();
        await Assert.That(id).IsEqualTo(0);
    }

    [Test]
    public async Task TryGetJsonElement_ReturnsDetachedCopy(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var found = """{"items":[{"id":1}]}""".TryGetJsonElement("items[0]", out var subtree);
        await Assert.That(found).IsTrue();
        await Assert.That(subtree.GetJsonValue<int>("id")).IsEqualTo(1);
    }

    [Test]
    public async Task TryGet_StillThrow_OnMalformedPathWildcardAndInvalidJson(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Assert.That(() => """{"a":1}""".TryGetJsonValue("a..b", out int _)).Throws<ArgumentException>();
        await Assert.That(() => """{"a":1}""".TryGetJsonValue("a[*]", out int _)).Throws<ArgumentException>();
        await Assert.That(() => "{".TryGetJsonValue("a", out int _)).Throws<JsonExtractionException>();
        await Assert.That(() => """{"a":1}""".TryGetJsonValue(null!, out int _)).Throws<ArgumentNullException>();
    }

    [Test]
    public void GetJsonValue_StillThrows_WhenTryWouldReturnFalse(CancellationToken cancellationToken)
    {
        Assert.Throws<JsonExtractionException>(() => """{"a":1}""".GetJsonValue<int>("a.b"));
        Assert.Throws<JsonExtractionException>(() => default(JsonElement).GetJsonValue<int>("a"));
    }
}
