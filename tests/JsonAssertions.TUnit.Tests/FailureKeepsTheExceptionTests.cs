using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using TUnit.Assertions.Exceptions;

namespace JsonAssertions.TUnit.Tests;

/// <summary>A failed deserialization keeps its exception as the inner exception of the failure: the test's own converter can
/// have thrown it, and its stack trace says where.</summary>
[Category("Smoke")]
[Timeout(5_000)]
internal sealed partial class FailureKeepsTheExceptionTests
{
    [Test]
    public async Task RoundtripsCleanlyVia_ConverterThrows_KeepsTheException(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        await KeepsTheConverterExceptionAsync(async () =>
            await Assert.That(new Broken(1)).RoundtripsCleanlyVia(BrokenJsonContext.Default.Broken));
    }

    [Test]
    public async Task HasJsonResponse_ConverterThrows_KeepsTheException(CancellationToken ct)
    {
        using var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("1", Encoding.UTF8, "application/json") };

        await KeepsTheConverterExceptionAsync(async () =>
            await Assert.That(response).HasJsonResponse(HttpStatusCode.OK, BrokenJsonContext.Default.Broken, new Broken(1), ct));
    }

    private static async Task KeepsTheConverterExceptionAsync(Func<Task> assertion)
    {
        var failure = await Assert.That(assertion).Throws<AssertionException>();

        await Assert.That(failure!.InnerException).IsTypeOf<JsonException>();
        await Assert.That(failure.InnerException!.StackTrace!).Contains(nameof(BrokenConverter), StringComparison.Ordinal);
    }

    /// <summary>A type whose converter writes a number and fails to read it.</summary>
    /// <param name="Id">The identifier.</param>
    [JsonConverter(typeof(BrokenConverter))]
    internal sealed record Broken(int Id);

    /// <summary>Throws when it reads, and writes the id.</summary>
    internal sealed class BrokenConverter : JsonConverter<Broken>
    {
        /// <inheritdoc />
        public override Broken Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => throw new JsonException("not a Broken");

        /// <inheritdoc />
        public override void Write(Utf8JsonWriter writer, Broken value, JsonSerializerOptions options)
            => writer.WriteNumberValue(value.Id);
    }

    /// <summary>The source-generated context of these tests.</summary>
    [JsonSerializable(typeof(Broken))]
    internal sealed partial class BrokenJsonContext : JsonSerializerContext;
}
