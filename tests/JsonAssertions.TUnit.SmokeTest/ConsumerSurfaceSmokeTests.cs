namespace Smoke.Consumer;

/// <summary>
/// Smoke tests proving that an external consumer can adopt JsonAssertions.TUnit with no
/// extra <c>using JsonAssertions.TUnit;</c> directive at the call site and no other wiring.
/// The test class lives in <c>Smoke.Consumer</c> deliberately: JsonAssertions.TUnit's own
/// test project is in the <c>JsonAssertions.TUnit.Tests</c> namespace, which inherits
/// parent-namespace visibility into <c>JsonAssertions.TUnit</c>. That inheritance would mask
/// any future namespace-resolution bug in the source-generated entry points. By placing this
/// file in a namespace with NO parent relationship to JsonAssertions.TUnit, this project is
/// the canonical regression coverage for the resolution-pathway bug class.
/// </summary>
[Category("ConsumerSurface")]
[Timeout(10_000)]
internal sealed class ConsumerSurfaceSmokeTests
{
    private const string SampleJson = """{"user":{"name":"alice","age":30},"items":[1,2,3]}""";

    /// <summary>
    /// Pins that <c>HasJsonProperty</c> on a JSON <see cref="string"/> resolves cleanly for an
    /// external consumer: the source-generator-emitted entry point in
    /// <c>TUnit.Assertions.Extensions</c> auto-imports alongside <c>Assert.That</c>.
    /// </summary>
    [Test]
    public async Task HasJsonPropertyOnStringResolvesAndPassesAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Assert.That(SampleJson).HasJsonProperty("user.name");
    }

    /// <summary>
    /// Pins that the negative <c>DoesNotHaveJsonProperty</c> entry point resolves and passes
    /// for an absent path.
    /// </summary>
    [Test]
    public async Task DoesNotHaveJsonPropertyOnStringResolvesAndPassesAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Assert.That(SampleJson).DoesNotHaveJsonProperty("user.email");
    }

    /// <summary>
    /// Pins that the <see cref="JsonElement"/> overload of <c>HasJsonProperty</c> resolves
    /// cleanly: the entry point is generated onto the <c>JsonElement</c> assertion source as
    /// well as the <c>string</c> one.
    /// </summary>
    [Test]
    public async Task HasJsonPropertyOnJsonElementResolvesAndPassesAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        using var document = JsonDocument.Parse(SampleJson);

        await Assert.That(document.RootElement).HasJsonProperty("user.name");
    }

    /// <summary>
    /// Pins that the value-at-path <c>HasJsonValue</c> entry point resolves cleanly for an
    /// external consumer across its string and numeric overloads.
    /// </summary>
    [Test]
    public async Task HasJsonValueResolvesAndPassesAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Assert.That(SampleJson).HasJsonValue("user.name", "alice");
        await Assert.That(SampleJson).HasJsonValue("user.age", 30);
    }

    /// <summary>
    /// Pins that the shape entry points (<c>HasJsonArrayLength</c>, <c>HasJsonValueKind</c>)
    /// resolve cleanly for an external consumer.
    /// </summary>
    [Test]
    public async Task ShapeAssertionsResolveAndPassAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Assert.That(SampleJson).HasJsonArrayLength("items", 3);
        await Assert.That(SampleJson).HasNonEmptyJsonArray("items");
        await Assert.That(SampleJson).HasJsonValueKind("items", JsonValueKind.Array);
    }

    /// <summary>
    /// Pins that the <see cref="HttpResponseMessage"/> entry point resolves cleanly for an
    /// external consumer: the body is read and the assertion runs against it. The required
    /// cancellation token is passed through.
    /// </summary>
    [Test]
    public async Task HttpResponseMessageEntryPointResolvesAndPassesAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        using var response = new HttpResponseMessage
        {
            Content = new StringContent(SampleJson, Encoding.UTF8, "application/json"),
        };

        await Assert.That(response).HasJsonProperty("user.name", ct);
        await Assert.That(response).HasJsonValue("user.age", 30, ct);
        await Assert.That(response).HasJsonArrayLength("items", 3, ct);
    }

    /// <summary>
    /// Pins that the 0.9.0 entry points resolve cleanly for an external consumer on a <see cref="string"/> and on a
    /// response: the numeric bounds (<c>HasJsonNumberAtLeast</c>, <c>HasJsonNumberGreaterThan</c>) with an
    /// <see cref="int"/> literal, and <c>HasJsonValueParsableAs&lt;T&gt;</c> with a predicate.
    /// </summary>
    [Test]
    public async Task NumberBoundsAndParsedPredicateResolveAndPassAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        const string status = """{"cycleGuid":"550e8400-e29b-41d4-a716-446655440000","totalMs":12.5,"objectCount":3}""";
        using var response = new HttpResponseMessage
        {
            Content = new StringContent(status, Encoding.UTF8, "application/json"),
        };

        await Assert.That(status).HasJsonNumberAtLeast("totalMs", 0);
        await Assert.That(status).HasJsonValueParsableAs<System.Guid>("cycleGuid", static id => id != System.Guid.Empty);
        await Assert.That(response).HasJsonNumberGreaterThan("objectCount", 0, ct);
        await Assert.That(response).HasJsonValueParsableAs<System.Guid>("cycleGuid", static id => id != System.Guid.Empty, ct);
    }

    /// <summary>
    /// Pins the README's "the list includes these elements, among others" pattern (v0.6.2) for an external consumer:
    /// <c>ContainsJson</c> with <c>IgnoreArrayOrder()</c> on a response that lists more entries, in another order.
    /// </summary>
    [Test]
    public async Task ListIncludesTheseElementsPatternResolvesAndPassesAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        using var response = new HttpResponseMessage
        {
            Content = new StringContent(
                """{"entries":[{"name":"queue","status":"Healthy"},{"name":"cache","status":"Healthy","ms":3},{"name":"db","status":"Healthy"}]}""",
                Encoding.UTF8,
                "application/json"),
        };

        await Assert.That(response).ContainsJson("""
            { "entries": [
                { "name": "db",    "status": "Healthy" },
                { "name": "cache", "status": "Healthy" } ] }
            """, o => o.IgnoreArrayOrder(), ct);
    }

    /// <summary>
    /// Pins that the 0.10.0 ProblemDetails forms resolve cleanly for an external consumer with the token passed
    /// positionally: <c>MatchesProblemDetails(status, ct)</c> and the forms that add a field at a time, and
    /// <c>MatchesValidationProblemDetails(status, errors, ct)</c>.
    /// </summary>
    [Test]
    public async Task ProblemDetailsPositionalTokenResolvesAndPassesAsync(CancellationToken ct)
    {
        using var problem = new HttpResponseMessage(System.Net.HttpStatusCode.Conflict)
        {
            Content = new StringContent(
                """{"title":"Out of stock","status":409,"detail":"Item 42 is sold out","errors":{"Quantity":["must be positive"]}}""",
                Encoding.UTF8,
                "application/problem+json"),
        };
        var errors = new System.Collections.Generic.Dictionary<string, string[]>(System.StringComparer.Ordinal)
        {
            ["Quantity"] = ["must be positive"],
        };

        await Assert.That(problem).MatchesProblemDetails(409, ct);
        await Assert.That(problem).MatchesProblemDetails(409, "Out of stock", ct);
        await Assert.That(problem).MatchesProblemDetails(409, "Out of stock", "Item 42 is sold out", ct);
        await Assert.That(problem).MatchesValidationProblemDetails(409, errors, ct);
        await Assert.That(problem).MatchesValidationProblemDetails(409, errors, "Out of stock", ct);
    }

    /// <summary>
    /// Pins that the 0.12.0 forms of <c>IsEquivalentJsonTo</c> resolve cleanly for an external consumer, although
    /// <c>Assert.That</c> takes a <c>JsonObject</c> and a <c>JsonArray</c> as a list: on a node, an object, an array and an
    /// element, with parsed JSON and with text as the expected document.
    /// </summary>
    [Test]
    public async Task ParsedJsonEquivalenceResolvesAndPassesAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var node = System.Text.Json.Nodes.JsonNode.Parse(SampleJson)!;
        using var document = JsonDocument.Parse(SampleJson);

        await Assert.That(node).IsEquivalentJsonTo(document.RootElement);
        await Assert.That(node.AsObject()).IsEquivalentJsonTo(SampleJson);
        await Assert.That(node["items"]!.AsArray()).IsEquivalentJsonTo("[3,2,1]", static options => options.IgnoreArrayOrder());
        await Assert.That(document.RootElement).IsEquivalentJsonTo(node);
        await Assert.That(SampleJson).IsEquivalentJsonTo(node);
    }
}
