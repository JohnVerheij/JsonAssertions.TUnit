using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TUnit.Assertions.Exceptions;
using static JsonAssertions.TUnit.Tests.RealUseTestSupport;

namespace JsonAssertions.TUnit.Tests;

/// <summary>
/// <c>HasJsonNumberAtLeast</c> and <c>HasJsonNumberGreaterThan</c>: the comparison is exact, by value, on every kind
/// of JSON number (integer, fraction, exponent, beyond <see cref="long"/> and beyond <see cref="double"/>), anything
/// that is not a JSON number fails with what was found, and an <see cref="int"/> literal bound binds without a cast.
/// </summary>
[Category("Smoke")]
[Timeout(10_000)]
internal sealed class NumberBoundAssertionsTests
{
    [Test]
    [Arguments("0", 0L, true, false)]
    [Arguments("1", 0L, true, true)]
    [Arguments("-1", 0L, false, false)]
    [Arguments("0.5", 0L, true, true)]
    [Arguments("-0.0000001", 0L, false, false)]
    [Arguments("0.0000001", 0L, true, true)]
    [Arguments("-0", 0L, true, false)]
    [Arguments("0.0", 0L, true, false)]
    [Arguments("-0.0", 0L, true, false)]
    [Arguments("1.0", 1L, true, false)]
    [Arguments("10e-1", 1L, true, false)]
    [Arguments("1.5", 1L, true, true)]
    [Arguments("0.99999999999999999999999999999999", 1L, false, false)]
    [Arguments("1.00000000000000000000000000000001", 1L, true, true)]
    [Arguments("-1.5", -1L, false, false)]
    [Arguments("-0.5", -1L, true, true)]
    [Arguments("-1", -2L, true, true)]
    [Arguments("-3", -2L, false, false)]
    [Arguments("-12.5", -12L, false, false)]
    [Arguments("9007199254740993", 9007199254740992L, true, true)]
    [Arguments("9007199254740992", 9007199254740993L, false, false)]
    [Arguments("9223372036854775807", long.MaxValue, true, false)]
    [Arguments("9223372036854775808", long.MaxValue, true, true)]
    [Arguments("-9223372036854775809", long.MinValue, false, false)]
    [Arguments("-9223372036854775808", long.MinValue, true, false)]
    [Arguments("1e400", long.MaxValue, true, true)]
    [Arguments("-1e400", long.MinValue, false, false)]
    [Arguments("1e-400", 0L, true, true)]
    [Arguments("-1e-400", 0L, false, false)]
    [Arguments("12e1", 120L, true, false)]
    [Arguments("12e1", 119L, true, true)]
    [Arguments("1.2E+2", 121L, false, false)]
    [Arguments("100", 99L, true, true)]
    [Arguments("100.0000000000000000001", 100L, true, true)]
    [Arguments("99.99999999999999999999", 100L, false, false)]
    public async Task Bound_ComparesTheNumberExactly(string literal, long bound, bool atLeast, bool greaterThan, CancellationToken cancellationToken)
    {
        var json = "{\"v\":" + literal + "}";

        await Assert.That(await PassesAsync(async () => await Assert.That(json).HasJsonNumberAtLeast("v", bound))).IsEqualTo(atLeast);
        await Assert.That(await PassesAsync(async () => await Assert.That(json).HasJsonNumberGreaterThan("v", bound))).IsEqualTo(greaterThan);
    }

    [Test]
    [Arguments("\"12\"", "found \"12\", which is not a JSON number")]
    [Arguments("null", "found null, which is not a JSON number")]
    [Arguments("true", "found true, which is not a JSON number")]
    [Arguments("{}", "found an Object, which is not a JSON number")]
    [Arguments("[1]", "found an Array, which is not a JSON number")]
    public async Task NotANumber_FailsWithWhatWasFound(string literal, string expected, CancellationToken cancellationToken)
    {
        var json = "{\"v\":" + literal + "}";

        var atLeast = await MessageOfAsync(async () => await Assert.That(json).HasJsonNumberAtLeast("v", 0));
        var greaterThan = await MessageOfAsync(async () => await Assert.That(json).HasJsonNumberGreaterThan("v", 0));

        await Assert.That(atLeast).Contains("but " + expected);
        await Assert.That(greaterThan).Contains("but " + expected);
    }

    [Test]
    public async Task MissingPath_FailsWithWhereThePathStopped(CancellationToken cancellationToken)
    {
        var message = await MessageOfAsync(async () => await Assert.That("""{"a":{}}""").HasJsonNumberAtLeast("a.ms", 0));

        await Assert.That(message).Contains("but resolved as far as 'a', which has no property 'ms'");
    }

    [Test]
    public async Task WildcardPath_Throws(CancellationToken cancellationToken)
    {
        await Assert.That(async () => await Assert.That("""{"a":[1]}""").HasJsonNumberAtLeast("a[*]", 0))
            .Throws<ArgumentException>();
        await Assert.That(async () => await Assert.That("""{"a":[1]}""").HasJsonNumberGreaterThan("a[*]", 0))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task DefaultElement_Fails(CancellationToken cancellationToken)
    {
        var message = await MessageOfAsync(async () => await Assert.That(default(JsonElement)).HasJsonNumberAtLeast("v", 0));

        await Assert.That(message).Contains("the JsonElement is default: it holds no JSON value");
    }

    [Test]
    public async Task JsonElement_PassesAndFails(CancellationToken cancellationToken)
    {
        using var document = JsonDocument.Parse("""{"timings":{"totalMs":12.5},"count":0}""");
        var root = document.RootElement;

        await Assert.That(root).HasJsonNumberAtLeast("timings.totalMs", 0);
        await Assert.That(root).HasJsonNumberGreaterThan("timings.totalMs", 12);
        await Assert.That(await PassesAsync(async () => await Assert.That(root).HasJsonNumberGreaterThan("count", 0))).IsFalse();
        await Assert.That(await PassesAsync(async () => await Assert.That(root).HasJsonNumberAtLeast("timings.totalMs", 13))).IsFalse();
    }

    [Test]
    public async Task Response_PassesAndFails(CancellationToken cancellationToken)
    {
        using var passing = Buffered("""{"objectCount":3,"totalDurationMs":0}""");
        using var failing = Buffered("""{"objectCount":0,"totalDurationMs":-1}""");

        await Assert.That(passing).HasJsonNumberGreaterThan("objectCount", 0, cancellationToken);
        await Assert.That(passing).HasJsonNumberAtLeast("totalDurationMs", 0, cancellationToken);
        await Assert.That(await PassesAsync(async () => await Assert.That(failing).HasJsonNumberGreaterThan("objectCount", 0, cancellationToken))).IsFalse();
        await Assert.That(await PassesAsync(async () => await Assert.That(failing).HasJsonNumberAtLeast("totalDurationMs", 0, cancellationToken))).IsFalse();
    }

    [Test]
    public async Task Response_Null_Throws(CancellationToken cancellationToken)
    {
        await Assert.That(() => HttpResponseMessageAssertions.HasJsonNumberAtLeast(null!, "v", 0, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => HttpResponseMessageAssertions.HasJsonNumberGreaterThan(null!, "v", 0, cancellationToken)).Throws<ArgumentNullException>();
    }

    /// <summary>An <see cref="int"/> literal, an <see cref="int"/> variable and a <see cref="long"/> variable bind
    /// to the <see cref="long"/> bound without a cast; the receiver forms all take it.</summary>
    [Test]
    public async Task Bound_IntLiteralAndVariables_Bind(CancellationToken cancellationToken)
    {
        const string json = """{"v":5}""";
        var intBound = 5;
        var longBound = 4L;
        using var response = Buffered(json);

        await Assert.That(json).HasJsonNumberAtLeast("v", 0);
        await Assert.That(json).HasJsonNumberAtLeast("v", intBound);
        await Assert.That(json).HasJsonNumberGreaterThan("v", longBound);
        await Assert.That(response).HasJsonNumberAtLeast("v", 0, cancellationToken);
        await Assert.That(response).HasJsonNumberGreaterThan("v", intBound - 1, cancellationToken: cancellationToken);
    }

    /// <summary>A literal with a huge exponent or a long run of zeros is compared without materializing its value, so
    /// it decides at once; a comparison that materialized one would run into the class timeout.</summary>
    [Test]
    public async Task HostileLiterals_DecideAtOnce(CancellationToken cancellationToken)
    {
        var zeros = "0." + new string('0', 100_000) + "1";

        await Assert.That("""{"v":1e999999999}""").HasJsonNumberGreaterThan("v", long.MaxValue);
        await Assert.That(await PassesAsync(async () => await Assert.That("""{"v":-1e999999999}""").HasJsonNumberGreaterThan("v", long.MinValue))).IsFalse();
        await Assert.That(await PassesAsync(async () => await Assert.That("""{"v":1e-999999999}""").HasJsonNumberGreaterThan("v", 0))).IsTrue();
        await Assert.That("{\"v\":" + zeros + "}").HasJsonNumberGreaterThan("v", 0);
        await Assert.That(await PassesAsync(async () => await Assert.That("{\"v\":-" + zeros + "}").HasJsonNumberAtLeast("v", 0))).IsFalse();
    }

    /// <summary>The sites the numeric matchers were made for, from a consumer test suite: health and status
    /// timings that must not be negative, and counts that must be positive.</summary>
    [Test]
    public async Task RealUse_ConsumerTimingsAndCounts(CancellationToken cancellationToken)
    {
        using var health = Buffered("""{"status":"Healthy","totalDurationMs":4,"entries":{}}""");
        using var reconnect = Buffered("""{"reconnectDurationMs":12.75}""");
        using var deleted = Buffered("""{"deletedCount":2}""");
        using var negative = Buffered("""{"totalDurationMs":-3}""");
        using var asText = Buffered("""{"totalDurationMs":"4"}""");
        using var none = Buffered("""{"deletedCount":0}""");

        await Assert.That(health).HasJsonNumberAtLeast("totalDurationMs", 0, cancellationToken);
        await Assert.That(reconnect).HasJsonNumberAtLeast("reconnectDurationMs", 0, cancellationToken);
        await Assert.That(deleted).HasJsonNumberGreaterThan("deletedCount", 0, cancellationToken);

        var negativeText = await MessageOfAsync(async () => await Assert.That(negative).HasJsonNumberAtLeast("totalDurationMs", 0, cancellationToken));
        var asTextText = await MessageOfAsync(async () => await Assert.That(asText).HasJsonNumberAtLeast("totalDurationMs", 0, cancellationToken));
        var noneText = await MessageOfAsync(async () => await Assert.That(none).HasJsonNumberGreaterThan("deletedCount", 0, cancellationToken));

        await Assert.That(negativeText).StartsWith("Expected to have a JSON number of at least 0 at path 'totalDurationMs'\nbut found -3");
        await Assert.That(asTextText).Contains("but found \"4\", which is not a JSON number");
        await Assert.That(noneText).StartsWith("Expected to have a JSON number greater than 0 at path 'deletedCount'\nbut found 0");
    }

    private static async Task<bool> PassesAsync(Func<Task> assertion)
        => await MessageOfAsync(assertion) is null;

    private static async Task<string?> MessageOfAsync(Func<Task> assertion)
    {
        try
        {
            await assertion();
            return null;
        }
        catch (AssertionException ex)
        {
            return ex.Message;
        }
    }
}
