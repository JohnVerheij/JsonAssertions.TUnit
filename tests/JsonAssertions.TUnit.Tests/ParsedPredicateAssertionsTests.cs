using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TUnit.Assertions.Exceptions;
using static JsonAssertions.TUnit.Tests.RealUseTestSupport;

namespace JsonAssertions.TUnit.Tests;

/// <summary>
/// <c>HasJsonValueParsableAs&lt;T&gt;(path, predicate)</c> on the three receivers: the failure says which step failed
/// (the path, the kind, the parse, or the predicate) and, for a value that parsed, shows the parsed value.
/// </summary>
[Category("Smoke")]
[Timeout(10_000)]
internal sealed class ParsedPredicateAssertionsTests
{
    private const string Empty = "00000000-0000-0000-0000-000000000000";
    private const string Id = "550e8400-e29b-41d4-a716-446655440000";

    [Test]
    public async Task String_PredicateHolds_Passes(CancellationToken cancellationToken)
        => await Assert.That("{\"id\":\"" + Id + "\"}").HasJsonValueParsableAs<Guid>("id", static id => id != Guid.Empty);

    [Test]
    public async Task String_PredicateFails_ShowsTheParsedValue(CancellationToken cancellationToken)
    {
        var message = await MessageOfAsync(async () =>
            await Assert.That("{\"id\":\"" + Empty + "\"}").HasJsonValueParsableAs<Guid>("id", static id => id != Guid.Empty));

        await Assert.That(message).Contains(
            "Expected to have a JSON string parseable as the given type and matching the predicate at path 'id'\n"
            + "but found \"" + Empty + "\", parsed as Guid " + Empty + ", which does not match the predicate");
    }

    [Test]
    public async Task String_NotParsable_SaysSo(CancellationToken cancellationToken)
    {
        var message = await MessageOfAsync(async () =>
            await Assert.That("""{"id":"not-a-guid"}""").HasJsonValueParsableAs<Guid>("id", static id => id != Guid.Empty));

        await Assert.That(message).Contains("but found \"not-a-guid\", which does not parse as Guid");
    }

    [Test]
    public async Task String_NotAString_ShowsTheValue(CancellationToken cancellationToken)
    {
        var message = await MessageOfAsync(async () =>
            await Assert.That("""{"id":42}""").HasJsonValueParsableAs<Guid>("id", static id => id != Guid.Empty));

        await Assert.That(message).Contains("but found 42, which is not a JSON string");
    }

    [Test]
    public async Task String_MissingPath_SaysWhereItStopped(CancellationToken cancellationToken)
    {
        var message = await MessageOfAsync(async () =>
            await Assert.That("""{"a":{}}""").HasJsonValueParsableAs<Guid>("a.id", static id => id != Guid.Empty));

        await Assert.That(message).Contains("but resolved as far as 'a', which has no property 'id'");
    }

    [Test]
    public async Task Element_PassesAndFails(CancellationToken cancellationToken)
    {
        using var document = JsonDocument.Parse("""{"at":"2026-05-15T08:30:00+02:00"}""");
        var root = document.RootElement;

        await Assert.That(root).HasJsonValueParsableAs<DateTimeOffset>("at", static at => at.Year == 2026);
        var message = await MessageOfAsync(async () =>
            await Assert.That(root).HasJsonValueParsableAs<DateTimeOffset>("at", static at => at.Year == 2025));

        await Assert.That(message).Contains(
            "but found \"2026-05-15T08:30:00+02:00\", parsed as DateTimeOffset 2026-05-15T08:30:00.0000000+02:00, which does not match the predicate");
    }

    [Test]
    public async Task Response_PassesAndFails(CancellationToken cancellationToken)
    {
        using var passing = Buffered("{\"cycleGuid\":\"" + Id + "\"}");
        using var failing = Buffered("{\"cycleGuid\":\"" + Empty + "\"}");

        await Assert.That(passing).HasJsonValueParsableAs<Guid>("cycleGuid", static id => id != Guid.Empty, cancellationToken);
        var message = await MessageOfAsync(async () =>
            await Assert.That(failing).HasJsonValueParsableAs<Guid>("cycleGuid", static id => id != Guid.Empty, cancellationToken));

        await Assert.That(message).Contains("parsed as Guid " + Empty + ", which does not match the predicate");
    }

    /// <summary>A parsed <see cref="string"/> renders as a JSON string literal: a line break in it is escaped, a long
    /// value is capped, and an empty text and the text <c>null</c> stay visible.</summary>
    [Test]
    public async Task ParsedValue_String_IsQuotedEscapedAndCapped(CancellationToken cancellationToken)
    {
        var longText = new string('x', 80);
        var lineBreak = await MessageOfAsync(async () =>
            await Assert.That("""{"s":"a\nb"}""").HasJsonValueParsableAs<string>("s", static s => s.Length > 5));
        var capped = await MessageOfAsync(async () =>
            await Assert.That("{\"s\":\"" + longText + "\"}").HasJsonValueParsableAs<string>("s", static s => s.Length < 5));
        var empty = await MessageOfAsync(async () =>
            await Assert.That("""{"s":""}""").HasJsonValueParsableAs<string>("s", static s => s.Length > 0));
        var nullText = await MessageOfAsync(async () =>
            await Assert.That("""{"s":"null"}""").HasJsonValueParsableAs<string>("s", static s => s.Length > 5));

        await Assert.That(lineBreak).Contains("parsed as String \"a\\nb\", which does not match the predicate");
        await Assert.That(capped).Contains("parsed as String \"" + new string('x', 60) + "...\", which does not match the predicate");
        await Assert.That(empty).Contains("parsed as String \"\", which does not match the predicate");
        await Assert.That(nullText).Contains("parsed as String \"null\", which does not match the predicate");
    }

    /// <summary>A parsed date or time renders in the round-trip format, with its fraction and its offset or kind, the
    /// same in every culture. A <see cref="DateTime"/> read from a UTC text is a local time, as
    /// <see cref="DateTime.TryParse(string, IFormatProvider, out DateTime)"/> gives it, and shows the local offset.</summary>
    [Test]
    public async Task ParsedValue_DateAndTime_RenderRoundTrip(CancellationToken cancellationToken)
    {
        var dateTime = await MessageOfAsync(async () =>
            await Assert.That("""{"t":"2026-11-30T10:15:00.9876543"}""").HasJsonValueParsableAs<DateTime>("t", static t => t.Year < 2025));
        var utc = await MessageOfAsync(async () =>
            await Assert.That("""{"t":"2026-11-30T10:15:00.9876543Z"}""").HasJsonValueParsableAs<DateTime>("t", static t => t.Year < 2025));
        var offset = await MessageOfAsync(async () =>
            await Assert.That("""{"t":"2026-11-30T10:15:00.5+01:00"}""").HasJsonValueParsableAs<DateTimeOffset>("t", static t => t.Year < 2025));
        var date = await MessageOfAsync(async () =>
            await Assert.That("""{"d":"2026-11-30"}""").HasJsonValueParsableAs<DateOnly>("d", static d => d.Year < 2025));
        var time = await MessageOfAsync(async () =>
            await Assert.That("""{"t":"10:15:00.25"}""").HasJsonValueParsableAs<TimeOnly>("t", static t => t.Hour < 10));
        var utcAsLocal = DateTime.Parse("2026-11-30T10:15:00.9876543Z", CultureInfo.InvariantCulture).ToString("O", CultureInfo.InvariantCulture);

        await Assert.That(dateTime).Contains("parsed as DateTime 2026-11-30T10:15:00.9876543, which does not match the predicate");
        await Assert.That(utc).Contains("parsed as DateTime " + utcAsLocal + ", which does not match the predicate");
        await Assert.That(offset).Contains("parsed as DateTimeOffset 2026-11-30T10:15:00.5000000+01:00, which does not match the predicate");
        await Assert.That(date).Contains("parsed as DateOnly 2026-11-30, which does not match the predicate");
        await Assert.That(time).Contains("parsed as TimeOnly 10:15:00.2500000, which does not match the predicate");
    }

    /// <summary>A parsed value of a type that is neither a string, a date or time, nor <see cref="IFormattable"/>
    /// renders with its own <see cref="object.ToString"/>.</summary>
    [Test]
    public async Task ParsedValue_NotFormattable_RendersWithToString(CancellationToken cancellationToken)
    {
        var message = await MessageOfAsync(async () =>
            await Assert.That("""{"t":"some"}""").HasJsonValueParsableAs<NullableToken>("t", static t => t is null));

        await Assert.That(message).Contains("but found \"some\", parsed as NullableToken some, which does not match the predicate");
    }

    /// <summary>A parse that succeeds with a <see langword="null"/> result renders the parsed value as <c>null</c>.</summary>
    [Test]
    public async Task ParsedValue_Null_RendersAsNull(CancellationToken cancellationToken)
    {
        var message = await MessageOfAsync(async () =>
            await Assert.That("""{"t":"none"}""").HasJsonValueParsableAs<NullableToken>("t", static t => t is not null));

        await Assert.That(message).Contains("but found \"none\", parsed as NullableToken null, which does not match the predicate");
        await Assert.That("""{"t":"some"}""").HasJsonValueParsableAs<NullableToken>("t", static t => t is not null);
    }

    [Test]
    public async Task NullPredicate_Throws(CancellationToken cancellationToken)
    {
        using var document = JsonDocument.Parse("""{"id":"x"}""");
        using var response = Buffered("""{"id":"x"}""");

        await Assert.That(() => JsonValueAssertions.HasJsonValueParsableAs<Guid>("""{"id":"x"}""", "id", null!)).Throws<ArgumentNullException>();
        await Assert.That(() => JsonValueAssertions.HasJsonValueParsableAs<Guid>(document.RootElement, "id", null!)).Throws<ArgumentNullException>();
        await Assert.That(() => HttpResponseMessageAssertions.HasJsonValueParsableAs<Guid>(response, "id", null!, cancellationToken)).Throws<ArgumentNullException>();
        await Assert.That(() => HttpResponseMessageAssertions.HasJsonValueParsableAs<Guid>(null!, "id", static _ => true, cancellationToken)).Throws<ArgumentNullException>();
    }

    /// <summary>The overload without a predicate keeps binding as before, with and without the token.</summary>
    [Test]
    public async Task WithoutPredicate_StillBinds(CancellationToken cancellationToken)
    {
        using var response = Buffered("{\"id\":\"" + Id + "\"}");

        await Assert.That("{\"id\":\"" + Id + "\"}").HasJsonValueParsableAs<Guid>("id");
        await Assert.That(response).HasJsonValueParsableAs<Guid>("id", cancellationToken);
        await Assert.That(response).HasJsonValueParsableAs<Guid>("id", cancellationToken: cancellationToken);
    }

    /// <summary>The sites the overload was made for, from a consumer test suite: a cycle GUID that must not be empty,
    /// and a timestamp that must be a valid date of a recent year.</summary>
    [Test]
    public async Task RealUse_ConsumerGuidAndTimestamp(CancellationToken cancellationToken)
    {
        using var cycle = Buffered("{\"cycleGuid\":\"" + Id + "\"}");
        using var emptyCycle = Buffered("{\"cycleGuid\":\"" + Empty + "\"}");
        using var badCycle = Buffered("""{"cycleGuid":"cycle-1"}""");
        using var status = Buffered("""{"timestamp":"2026-11-30T10:15:00.1234567Z"}""");
        using var oldStatus = Buffered("""{"timestamp":"2020-01-01T00:00:00Z"}""");
        using var noDate = Buffered("""{"timestamp":"yesterday"}""");

        await Assert.That(cycle).HasJsonValueParsableAs<Guid>("cycleGuid", static g => g != Guid.Empty, cancellationToken);
        await Assert.That(status).HasJsonValueParsableAs<DateTime>("timestamp", static t => t.Year >= 2025, cancellationToken);

        await Assert.That(await MessageOfAsync(async () => await Assert.That(emptyCycle)
            .HasJsonValueParsableAs<Guid>("cycleGuid", static g => g != Guid.Empty, cancellationToken))).Contains("which does not match the predicate");
        await Assert.That(await MessageOfAsync(async () => await Assert.That(badCycle)
            .HasJsonValueParsableAs<Guid>("cycleGuid", static g => g != Guid.Empty, cancellationToken))).Contains("which does not parse as Guid");
        await Assert.That(await MessageOfAsync(async () => await Assert.That(oldStatus)
            .HasJsonValueParsableAs<DateTime>("timestamp", static t => t.Year >= 2025, cancellationToken))).Contains("which does not match the predicate");
        await Assert.That(await MessageOfAsync(async () => await Assert.That(noDate)
            .HasJsonValueParsableAs<DateTime>("timestamp", static t => t.Year >= 2025, cancellationToken))).Contains("which does not parse as DateTime");
    }

    private static async Task<string> MessageOfAsync(Func<Task> failing)
    {
        try
        {
            await failing();
            return "(passed)";
        }
        catch (AssertionException ex)
        {
            return ex.Message;
        }
    }

    /// <summary>A type whose parse succeeds with a <see langword="null"/> result for the text <c>none</c>, and with
    /// an instance for <c>some</c>.</summary>
    internal sealed class NullableToken : IParsable<NullableToken>
    {
        /// <inheritdoc/>
        public static NullableToken Parse(string s, IFormatProvider? provider)
            => TryParse(s, provider, out var result) ? result : throw new FormatException("Expected 'none' or 'some'.");

        /// <inheritdoc/>
        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out NullableToken result)
        {
            result = string.Equals(s, "some", StringComparison.Ordinal) ? new NullableToken() : null!;
            return string.Equals(s, "none", StringComparison.Ordinal) || result is not null;
        }

        /// <inheritdoc/>
        public override string ToString() => "some";
    }
}
