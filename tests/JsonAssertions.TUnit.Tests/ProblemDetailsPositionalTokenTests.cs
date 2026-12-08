using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TUnit.Assertions.Exceptions;
using static JsonAssertions.TUnit.Tests.RealUseTestSupport;
using Generated = TUnit.Assertions.Extensions.HttpResponseMessageAssertions;

namespace JsonAssertions.TUnit.Tests;

/// <summary>
/// The shorter forms of <c>MatchesProblemDetails</c> and <c>MatchesValidationProblemDetails</c>, which take the token
/// positionally: each asserts the fields it takes and leaves the others out, through the chain and through the
/// generated class name, a call that the full form also accepts still binds the full form, and a canceled token cancels
/// each form.
/// </summary>
[Category("Smoke")]
[Timeout(10_000)]
internal sealed class ProblemDetailsPositionalTokenTests
{
    private const string Problem =
        """{"type":"https://example.com/probs/out-of-stock","title":"Out of stock","status":409,"detail":"Item 42 is sold out","instance":"/orders/7"}""";

    private const string Validation =
        """{"type":"https://example.com/probs/validation","title":"Invalid","status":400,"detail":"See errors","instance":"/orders","errors":{"Quantity":["must be positive"]}}""";

    private static readonly Dictionary<string, string[]> Errors = new(StringComparer.Ordinal) { ["Quantity"] = ["must be positive"] };

    private static HttpResponseMessage ProblemResponse(string body = Problem, HttpStatusCode status = HttpStatusCode.Conflict)
        => Buffered(body, status, "application/problem+json");

    [Test]
    public async Task MatchesProblemDetails_EachShorterForm_PassesWithThePositionalToken(CancellationToken ct)
    {
        using var response = ProblemResponse();

        await Assert.That(response).MatchesProblemDetails(409, ct);
        await Assert.That(response).MatchesProblemDetails(409, "Out of stock", ct);
        await Assert.That(response).MatchesProblemDetails(409, "Out of stock", "Item 42 is sold out", ct);
        await Assert.That(response).MatchesProblemDetails(409, "Out of stock", "Item 42 is sold out", "https://example.com/probs/out-of-stock", ct);
        await Assert.That(response).MatchesProblemDetails(409, "Out of stock", "Item 42 is sold out", "https://example.com/probs/out-of-stock", "/orders/7", ct);
    }

    /// <summary>A shorter form does not assert the fields it leaves out: each field of the body holds another value,
    /// so a form that passed one of its arguments on to a field it leaves out would fail.</summary>
    [Test]
    public async Task MatchesProblemDetails_EachShorterForm_LeavesOutTheFieldsItDoesNotTake(CancellationToken ct)
    {
        using var response = ProblemResponse("""{"title":"t","status":409,"detail":"d","type":"y","instance":"i"}""");

        await Assert.That(response).MatchesProblemDetails(409, ct);
        await Assert.That(response).MatchesProblemDetails(409, "t", ct);
        await Assert.That(response).MatchesProblemDetails(409, "t", "d", ct);
        await Assert.That(response).MatchesProblemDetails(409, "t", "d", "y", ct);
        await Assert.That(response).MatchesProblemDetails(409, null, null, null, ct);
    }

    [Test]
    [Arguments(1, "title")]
    [Arguments(2, "detail")]
    [Arguments(3, "type")]
    [Arguments(4, "instance")]
    public async Task MatchesProblemDetails_EachForm_FailsOnTheLastFieldItTakes(int fields, string field, CancellationToken ct)
    {
        using var response = ProblemResponse();

        Func<Task> assertion = fields switch
        {
            1 => async () => await Assert.That(response).MatchesProblemDetails(409, "other", ct),
            2 => async () => await Assert.That(response).MatchesProblemDetails(409, null, "other", ct),
            3 => async () => await Assert.That(response).MatchesProblemDetails(409, null, null, "other", ct),
            _ => async () => await Assert.That(response).MatchesProblemDetails(409, null, null, null, "other", ct),
        };

        var ex = await Assert.That(assertion).Throws<AssertionException>();

        await Assert.That(ex!.Message).Contains("but 1 field differed:\n  " + field + ": ");
    }

    [Test]
    public async Task MatchesProblemDetails_StatusOnlyForm_FailsOnTheStatus(CancellationToken ct)
    {
        using var response = ProblemResponse();

        var ex = await Assert.That(async () => await Assert.That(response).MatchesProblemDetails(404, ct))
            .Throws<AssertionException>();

        await Assert.That(ex!.Message).Contains("but 2 fields differed:\n  HTTP status: 409 Conflict (expected 404)\n  status: 409 (expected 404)");
    }

    /// <summary>The call line of the failure shows the arguments as written, without an empty slot for each field the
    /// test left out.</summary>
    [Test]
    public async Task MatchesProblemDetails_ShorterForm_CallLineHasNoEmptySlots(CancellationToken ct)
    {
        using var response = ProblemResponse();

        var statusOnly = await Assert.That(async () => await Assert.That(response).MatchesProblemDetails(404, ct))
            .Throws<AssertionException>();
        var withTitle = await Assert.That(async () => await Assert.That(response).MatchesProblemDetails(404, "Out of stock", ct))
            .Throws<AssertionException>();

        await Assert.That(statusOnly!.Message).EndsWith("\n\nat Assert.That(response).MatchesProblemDetails(404, ct)");
        await Assert.That(withTitle!.Message).EndsWith("\n\nat Assert.That(response).MatchesProblemDetails(404, \"Out of stock\", ct)");
    }

    [Test]
    public async Task MatchesProblemDetails_ShorterForms_ThroughTheGeneratedClassName(CancellationToken ct)
    {
        using var response = ProblemResponse();

        await Generated.MatchesProblemDetails(Assert.That(response), 409, ct);
        await Generated.MatchesProblemDetails(Assert.That(response), 409, "Out of stock", ct);
        await Generated.MatchesProblemDetails(Assert.That(response), 409, "Out of stock", "Item 42 is sold out", ct);
        await Generated.MatchesProblemDetails(
            Assert.That(response), 409, "Out of stock", "Item 42 is sold out", "https://example.com/probs/out-of-stock", ct);
    }

    /// <summary>A call that the full form also accepts binds the full form, as before the shorter forms existed: its
    /// call line keeps an empty slot for each field it leaves out.</summary>
    [Test]
    public async Task MatchesProblemDetails_CallTheFullFormAccepts_StillBindsTheFullForm(CancellationToken ct)
    {
        using var response = ProblemResponse();

        var named = await Assert.That(async () => await Assert.That(response).MatchesProblemDetails(404, cancellationToken: ct))
            .Throws<AssertionException>();
        var titleNamed = await Assert.That(async () => await Assert.That(response).MatchesProblemDetails(404, title: "Out of stock", cancellationToken: ct))
            .Throws<AssertionException>();

        await Assert.That(named!.Message).EndsWith("\n\nat Assert.That(response).MatchesProblemDetails(404, , , , , ct)");
        await Assert.That(titleNamed!.Message).EndsWith("\n\nat Assert.That(response).MatchesProblemDetails(404, \"Out of stock\", , , , ct)");
    }

    [Test]
    public async Task MatchesProblemDetails_ShorterForms_ThrowOnANullSource(CancellationToken ct)
    {
        await Assert.That(() => Generated.MatchesProblemDetails<HttpResponseMessage>(null!, 409, ct)).Throws<ArgumentNullException>();
        await Assert.That(() => Generated.MatchesProblemDetails<HttpResponseMessage>(null!, 409, "t", ct)).Throws<ArgumentNullException>();
        await Assert.That(() => Generated.MatchesProblemDetails<HttpResponseMessage>(null!, 409, "t", "d", ct)).Throws<ArgumentNullException>();
        await Assert.That(() => Generated.MatchesProblemDetails<HttpResponseMessage>(null!, 409, "t", "d", "y", ct)).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task MatchesValidationProblemDetails_EachShorterForm_PassesWithThePositionalToken(CancellationToken ct)
    {
        using var response = ProblemResponse(Validation, HttpStatusCode.BadRequest);

        await Assert.That(response).MatchesValidationProblemDetails(400, Errors, ct);
        await Assert.That(response).MatchesValidationProblemDetails(400, Errors, "Invalid", ct);
        await Assert.That(response).MatchesValidationProblemDetails(400, Errors, "Invalid", "See errors", ct);
        await Assert.That(response).MatchesValidationProblemDetails(400, Errors, "Invalid", "See errors", "https://example.com/probs/validation", ct);
        await Assert.That(response).MatchesValidationProblemDetails(
            400, Errors, "Invalid", "See errors", "https://example.com/probs/validation", "/orders", ct);
    }

    [Test]
    [Arguments(0, "errors.Quantity")]
    [Arguments(1, "title")]
    [Arguments(2, "detail")]
    [Arguments(3, "type")]
    public async Task MatchesValidationProblemDetails_EachShorterForm_FailsOnTheLastEntryItTakes(int fields, string entry, CancellationToken ct)
    {
        using var response = ProblemResponse(Validation, HttpStatusCode.BadRequest);
        var otherErrors = new Dictionary<string, string[]>(StringComparer.Ordinal) { ["Quantity"] = ["other"] };

        Func<Task> assertion = fields switch
        {
            0 => async () => await Assert.That(response).MatchesValidationProblemDetails(400, otherErrors, ct),
            1 => async () => await Assert.That(response).MatchesValidationProblemDetails(400, Errors, "other", ct),
            2 => async () => await Assert.That(response).MatchesValidationProblemDetails(400, Errors, null, "other", ct),
            _ => async () => await Assert.That(response).MatchesValidationProblemDetails(400, Errors, null, null, "other", ct),
        };

        var ex = await Assert.That(assertion).Throws<AssertionException>();

        await Assert.That(ex!.Message).Contains("but 1 entry differed:\n  " + entry + ": ");
    }

    [Test]
    public async Task MatchesValidationProblemDetails_ShorterForm_CallLineHasNoEmptySlots(CancellationToken ct)
    {
        using var response = ProblemResponse(Validation, HttpStatusCode.BadRequest);

        var ex = await Assert.That(async () => await Assert.That(response).MatchesValidationProblemDetails(422, Errors, ct))
            .Throws<AssertionException>();

        await Assert.That(ex!.Message).EndsWith("\n\nat Assert.That(response).MatchesValidationProblemDetails(422, Errors, ct)");
    }

    [Test]
    public async Task MatchesValidationProblemDetails_ShorterForms_ThroughTheGeneratedClassName(CancellationToken ct)
    {
        using var response = ProblemResponse(Validation, HttpStatusCode.BadRequest);

        await Generated.MatchesValidationProblemDetails(Assert.That(response), 400, Errors, ct);
        await Generated.MatchesValidationProblemDetails(Assert.That(response), 400, Errors, "Invalid", ct);
        await Generated.MatchesValidationProblemDetails(Assert.That(response), 400, Errors, "Invalid", "See errors", ct);
        await Generated.MatchesValidationProblemDetails(
            Assert.That(response), 400, Errors, "Invalid", "See errors", "https://example.com/probs/validation", ct);
    }

    [Test]
    public async Task MatchesValidationProblemDetails_ShorterForms_ThrowOnANullSourceOrNullMessages(CancellationToken ct)
    {
        using var response = ProblemResponse(Validation, HttpStatusCode.BadRequest);
        var nullMessages = new Dictionary<string, string[]>(StringComparer.Ordinal) { ["Quantity"] = null! };

        await Assert.That(() => Generated.MatchesValidationProblemDetails<HttpResponseMessage>(null!, 400, Errors, ct))
            .Throws<ArgumentNullException>();
        await Assert.That(() => Generated.MatchesValidationProblemDetails<HttpResponseMessage>(null!, 400, Errors, "t", ct))
            .Throws<ArgumentNullException>();
        await Assert.That(() => Generated.MatchesValidationProblemDetails<HttpResponseMessage>(null!, 400, Errors, "t", "d", ct))
            .Throws<ArgumentNullException>();
        await Assert.That(() => Generated.MatchesValidationProblemDetails<HttpResponseMessage>(null!, 400, Errors, "t", "d", "y", ct))
            .Throws<ArgumentNullException>();
        await Assert.That(async () => await Assert.That(response).MatchesValidationProblemDetails(400, nullMessages, ct))
            .Throws<ArgumentException>();
    }

    /// <summary>A token that is already canceled, passed positionally to any form, cancels the assertion.</summary>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    public async Task CanceledPositionalToken_CancelsEachForm(int fields, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        using var canceled = new CancellationTokenSource();
        await canceled.CancelAsync();
        using var problem = ProblemResponse();
        using var validation = ProblemResponse(Validation, HttpStatusCode.BadRequest);
        var token = canceled.Token;

        Func<Task> problemAssertion = fields switch
        {
            0 => async () => await Assert.That(problem).MatchesProblemDetails(409, token),
            1 => async () => await Assert.That(problem).MatchesProblemDetails(409, "Out of stock", token),
            2 => async () => await Assert.That(problem).MatchesProblemDetails(409, "Out of stock", null, token),
            3 => async () => await Assert.That(problem).MatchesProblemDetails(409, "Out of stock", null, null, token),
            _ => async () => await Assert.That(problem).MatchesProblemDetails(409, "Out of stock", null, null, null, token),
        };
        Func<Task> validationAssertion = fields switch
        {
            0 => async () => await Assert.That(validation).MatchesValidationProblemDetails(400, Errors, token),
            1 => async () => await Assert.That(validation).MatchesValidationProblemDetails(400, Errors, "Invalid", token),
            2 => async () => await Assert.That(validation).MatchesValidationProblemDetails(400, Errors, "Invalid", null, token),
            3 => async () => await Assert.That(validation).MatchesValidationProblemDetails(400, Errors, "Invalid", null, null, token),
            _ => async () => await Assert.That(validation).MatchesValidationProblemDetails(400, Errors, "Invalid", null, null, null, token),
        };

        await Assert.That(problemAssertion).Throws<OperationCanceledException>();
        await Assert.That(validationAssertion).Throws<OperationCanceledException>();
    }
}
