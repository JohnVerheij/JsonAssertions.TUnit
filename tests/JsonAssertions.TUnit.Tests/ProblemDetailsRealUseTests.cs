using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace JsonAssertions.TUnit.Tests;

/// <summary>
/// Real-use pass for the positional-token ProblemDetails forms, the way an integration test calls them: responses from a
/// real ASP.NET Core host over HTTP (<c>Results.Problem</c> and <c>Results.ValidationProblem</c>), asserted in a
/// <c>[Before(Test)]</c> hook, in the test body and in an <c>[After(Test)]</c> hook, by repeated tests that run in
/// parallel and by several requests at once, and with a token that is canceled before or during the body read.
/// </summary>
[Category("Smoke")]
[Timeout(30_000)]
internal sealed class ProblemDetailsRealUseTests : IDisposable
{
    private const string Title = "Out of stock";
    private const string Detail = "Item 42 is sold out";
    private const string Type = "https://example.com/probs/out-of-stock";
    private const string Instance = "/orders/7";

    private static readonly Dictionary<string, string[]> Errors = new(StringComparer.Ordinal) { ["Quantity"] = ["must be positive"] };

    private static WebApplication? _app;
    private static HttpClient? _client;

    private HttpResponseMessage? _fromHook;

    private static HttpClient Client => _client ?? throw new InvalidOperationException("The host has not started.");

    [Before(Class)]
    public static async Task StartTheHost(CancellationToken ct)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(static kestrel => kestrel.Listen(IPAddress.Loopback, 0));
        builder.Services.AddProblemDetails();
        _app = builder.Build();
        _app.MapGet("/problem", () => Results.Problem(Detail, Instance, StatusCodes.Status409Conflict, Title, Type));
        _app.MapGet("/validation", () => Results.ValidationProblem(Errors, "See errors", "/orders", title: "Invalid"));
        _app.MapGet("/slow", async (HttpContext context) =>
        {
            // The headers and the start of the body arrive; the rest never does, until the client gives up.
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsync("""{"status":""", context.RequestAborted);
            await context.Response.Body.FlushAsync(context.RequestAborted);
            await Task.Delay(Timeout.Infinite, context.RequestAborted);
        });
        await _app.StartAsync(ct);
        _client = new HttpClient { BaseAddress = new Uri(_app.Urls.First()) };
    }

    [After(Class)]
    public static async Task StopTheHost(CancellationToken ct)
    {
        _client?.Dispose();
        if (_app is not null)
        {
            await _app.StopAsync(ct);
            await _app.DisposeAsync();
        }
    }

    [Before(Test)]
    public async Task AssertInTheBeforeHook(CancellationToken ct)
    {
        _fromHook = await Client.GetAsync(new Uri("/problem", UriKind.Relative), ct);
        await Assert.That(_fromHook).MatchesProblemDetails(409, Title, ct);
    }

    [After(Test)]
    public async Task AssertInTheAfterHook(CancellationToken ct)
    {
        using var response = await Client.GetAsync(new Uri("/validation", UriKind.Relative), ct);
        await Assert.That(response).MatchesValidationProblemDetails(400, Errors, ct);

        // The response from the before hook is asserted again: its body is buffered.
        await Assert.That(_fromHook!).MatchesProblemDetails(409, ct);
    }

    /// <inheritdoc/>
    public void Dispose() => _fromHook?.Dispose();

    [Test]
    [Repeat(5)]
    public async Task EachForm_OnAResponseFromTheHost(CancellationToken ct)
    {
        using var problem = await Client.GetAsync(new Uri("/problem", UriKind.Relative), ct);
        using var validation = await Client.GetAsync(new Uri("/validation", UriKind.Relative), ct);

        await Assert.That(problem).MatchesProblemDetails(409, ct);
        await Assert.That(problem).MatchesProblemDetails(409, Title, ct);
        await Assert.That(problem).MatchesProblemDetails(409, Title, Detail, ct);
        await Assert.That(problem).MatchesProblemDetails(409, Title, Detail, Type, ct);
        await Assert.That(problem).MatchesProblemDetails(409, Title, Detail, Type, Instance, ct);
        await Assert.That(validation).MatchesValidationProblemDetails(400, Errors, ct);
        await Assert.That(validation).MatchesValidationProblemDetails(400, Errors, "Invalid", ct);
        await Assert.That(validation).MatchesValidationProblemDetails(400, Errors, "Invalid", "See errors", ct);
        await Assert.That(validation).MatchesValidationProblemDetails(
            400, Errors, "Invalid", "See errors", "https://tools.ietf.org/html/rfc9110#section-15.5.1", ct);
        await Assert.That(validation).MatchesValidationProblemDetails(
            400, Errors, "Invalid", "See errors", "https://tools.ietf.org/html/rfc9110#section-15.5.1", "/orders", ct);
    }

    /// <summary>The token of the test passed positionally, chained with <c>.And</c>, and in
    /// <c>Assert.Multiple()</c>.</summary>
    [Test]
    public async Task ShorterForms_ChainedAndInAssertMultiple(CancellationToken ct)
    {
        using var problem = await Client.GetAsync(new Uri("/problem", UriKind.Relative), ct);

        await Assert.That(problem).MatchesProblemDetails(409, ct).And.MatchesProblemDetails(409, Title, Detail, ct);
        using (Assert.Multiple())
        {
            await Assert.That(problem).MatchesProblemDetails(409, Title, ct);
            await Assert.That(problem).HasNonEmptyJsonString("traceId", ct);
        }
    }

    [Test]
    [Repeat(3)]
    public async Task EightRequestsAtOnce_EachAssertedWithTheShorterForms(CancellationToken ct)
    {
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(async () =>
        {
            using var problem = await Client.GetAsync(new Uri("/problem", UriKind.Relative), ct);
            using var validation = await Client.GetAsync(new Uri("/validation", UriKind.Relative), ct);

            await Assert.That(problem).MatchesProblemDetails(409, Title, ct);
            await Assert.That(problem).MatchesProblemDetails(409, Title, Detail, Type, ct);
            await Assert.That(validation).MatchesValidationProblemDetails(400, Errors, "Invalid", ct);
        }, ct)));
    }

    [Test]
    public async Task TokenCanceledBeforeTheRead_CancelsTheShorterForms(CancellationToken ct)
    {
        using var problem = await Client.GetAsync(new Uri("/problem", UriKind.Relative), HttpCompletionOption.ResponseHeadersRead, ct);
        using var canceled = new CancellationTokenSource();
        await canceled.CancelAsync();

        await Assert.That(async () => await Assert.That(problem).MatchesProblemDetails(409, canceled.Token))
            .Throws<OperationCanceledException>();
        await Assert.That(async () => await Assert.That(problem).MatchesProblemDetails(409, Title, canceled.Token))
            .Throws<OperationCanceledException>();

        // The body was not read, so a later assertion with the test's token still sees all of it.
        await Assert.That(problem).MatchesProblemDetails(409, Title, Detail, Type, Instance, ct);
    }

    /// <summary>A body that stops arriving: the positional token ends the read, and the exception says which read it
    /// was.</summary>
    [Test]
    public async Task TokenCanceledDuringTheRead_EndsTheShorterForms(CancellationToken ct)
    {
        using var problem = await Client.GetAsync(new Uri("/slow", UriKind.Relative), HttpCompletionOption.ResponseHeadersRead, ct);
        using var validation = await Client.GetAsync(new Uri("/slow", UriKind.Relative), HttpCompletionOption.ResponseHeadersRead, ct);
        using var problemBound = CancellationTokenSource.CreateLinkedTokenSource(ct);
        using var validationBound = CancellationTokenSource.CreateLinkedTokenSource(ct);
        await RealUseTestSupport.CancelWhileReadingAsync(problem, problemBound, ct);
        await RealUseTestSupport.CancelWhileReadingAsync(validation, validationBound, ct);

        var fromProblem = await Assert.That(async () => await Assert.That(problem).MatchesProblemDetails(400, problemBound.Token))
            .Throws<OperationCanceledException>();
        var fromValidation = await Assert.That(async () => await Assert.That(validation).MatchesValidationProblemDetails(400, Errors, validationBound.Token))
            .Throws<OperationCanceledException>();

        await Assert.That(fromProblem!.Message).Contains("response body");
        await Assert.That(fromValidation!.Message).Contains("response body");
    }
}
