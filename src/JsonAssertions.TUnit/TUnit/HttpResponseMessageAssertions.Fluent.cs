using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Threading;
using TUnit.Assertions.Core;

namespace TUnit.Assertions.Extensions;

/// <summary>
/// The extensions that TUnit generates for <see cref="JsonAssertions.TUnit.HttpResponseMessageAssertions"/>, here joined
/// by the shorter ProblemDetails forms written by hand: <c>MatchesProblemDetails(status, cancellationToken)</c> and the
/// forms that add <c>title</c>, <c>detail</c> and <c>type</c> in turn, and the same for
/// <c>MatchesValidationProblemDetails</c>. Each takes the token right after the last field it passes, so the token can
/// be passed positionally, and returns the assertion of the full form with <see langword="null"/> (not asserted) for the
/// fields it leaves out.
/// </summary>
/// <remarks>
/// <para>The token of a shorter form is required and the form has a lower overload resolution priority than the full
/// form. A call that the full form also accepts, such as <c>MatchesProblemDetails(400, cancellationToken: ct)</c> or a
/// positional <see langword="default"/> for a field, therefore binds the full form as it did before the shorter forms
/// existed; only a call that the full form rejects, such as <c>MatchesProblemDetails(400, ct)</c>, binds a shorter
/// form. The priority needs C# 13 or later at the call site.</para>
/// <para>The forms are written by hand because TUnit's generator copies every default of the source method into the
/// generated one: generated shorter forms would leave the full form's optional fields and the shorter forms'
/// optional token applicable to the same calls.</para>
/// </remarks>
public static partial class HttpResponseMessageAssertions
{
    /// <summary>Asserts the response is a valid RFC 7807 ProblemDetails with the expected <paramref name="status"/>;
    /// the other fields are not asserted. The token follows the status: <c>MatchesProblemDetails(400, ct)</c>.</summary>
    /// <typeparam name="TActual">The type of the response.</typeparam>
    /// <param name="source">The assertion source.</param>
    /// <param name="status">The expected status: both the HTTP status code of the response and the body's
    /// <c>status</c> field must equal it.</param>
    /// <param name="cancellationToken">Flows to the response-body read.</param>
    /// <param name="statusExpression">The caller's expression for <paramref name="status"/>.</param>
    /// <param name="cancellationTokenExpression">The caller's expression for <paramref name="cancellationToken"/>.</param>
    /// <returns>The assertion of the full form, with no field but the status to assert.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    [OverloadResolutionPriority(-1)]
    public static HttpResponseMessage_MatchesProblemDetails_Int_String_String_String_String_CancellationToken_Assertion MatchesProblemDetails<TActual>(
        this IAssertionSource<TActual> source,
        int status,
        CancellationToken cancellationToken,
        [CallerArgumentExpression(nameof(status))] string? statusExpression = null,
        [CallerArgumentExpression(nameof(cancellationToken))] string? cancellationTokenExpression = null)
        where TActual : HttpResponseMessage
    {
        ArgumentNullException.ThrowIfNull(source);
        source.Context.ExpressionBuilder.Append(".MatchesProblemDetails(").Append(statusExpression)
            .Append(", ").Append(cancellationTokenExpression).Append(')');
        return new HttpResponseMessage_MatchesProblemDetails_Int_String_String_String_String_CancellationToken_Assertion(
            Response(source), status, title: null, detail: null, type: null, instance: null, cancellationToken);
    }

    /// <summary>Asserts the response is a valid RFC 7807 ProblemDetails with the expected <paramref name="status"/> and
    /// <paramref name="title"/>; the other fields are not asserted. The token follows the title:
    /// <c>MatchesProblemDetails(400, "Bad Request", ct)</c>.</summary>
    /// <typeparam name="TActual">The type of the response.</typeparam>
    /// <param name="source">The assertion source.</param>
    /// <param name="status">The expected status: both the HTTP status code of the response and the body's
    /// <c>status</c> field must equal it.</param>
    /// <param name="title">The expected <c>title</c> field value, or <see langword="null"/> to skip.</param>
    /// <param name="cancellationToken">Flows to the response-body read.</param>
    /// <param name="statusExpression">The caller's expression for <paramref name="status"/>.</param>
    /// <param name="titleExpression">The caller's expression for <paramref name="title"/>.</param>
    /// <param name="cancellationTokenExpression">The caller's expression for <paramref name="cancellationToken"/>.</param>
    /// <returns>The assertion of the full form, with <c>detail</c>, <c>type</c> and <c>instance</c> not asserted.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    [OverloadResolutionPriority(-1)]
    public static HttpResponseMessage_MatchesProblemDetails_Int_String_String_String_String_CancellationToken_Assertion MatchesProblemDetails<TActual>(
        this IAssertionSource<TActual> source,
        int status,
        string? title,
        CancellationToken cancellationToken,
        [CallerArgumentExpression(nameof(status))] string? statusExpression = null,
        [CallerArgumentExpression(nameof(title))] string? titleExpression = null,
        [CallerArgumentExpression(nameof(cancellationToken))] string? cancellationTokenExpression = null)
        where TActual : HttpResponseMessage
    {
        ArgumentNullException.ThrowIfNull(source);
        source.Context.ExpressionBuilder.Append(".MatchesProblemDetails(").Append(statusExpression)
            .Append(", ").Append(titleExpression)
            .Append(", ").Append(cancellationTokenExpression).Append(')');
        return new HttpResponseMessage_MatchesProblemDetails_Int_String_String_String_String_CancellationToken_Assertion(
            Response(source), status, title, detail: null, type: null, instance: null, cancellationToken);
    }

    /// <summary>Asserts the response is a valid RFC 7807 ProblemDetails with the expected <paramref name="status"/>,
    /// <paramref name="title"/> and <paramref name="detail"/>; <c>type</c> and <c>instance</c> are not asserted. The
    /// token follows the detail.</summary>
    /// <typeparam name="TActual">The type of the response.</typeparam>
    /// <param name="source">The assertion source.</param>
    /// <param name="status">The expected status: both the HTTP status code of the response and the body's
    /// <c>status</c> field must equal it.</param>
    /// <param name="title">The expected <c>title</c> field value, or <see langword="null"/> to skip.</param>
    /// <param name="detail">The expected <c>detail</c> field value, or <see langword="null"/> to skip.</param>
    /// <param name="cancellationToken">Flows to the response-body read.</param>
    /// <param name="statusExpression">The caller's expression for <paramref name="status"/>.</param>
    /// <param name="titleExpression">The caller's expression for <paramref name="title"/>.</param>
    /// <param name="detailExpression">The caller's expression for <paramref name="detail"/>.</param>
    /// <param name="cancellationTokenExpression">The caller's expression for <paramref name="cancellationToken"/>.</param>
    /// <returns>The assertion of the full form, with <c>type</c> and <c>instance</c> not asserted.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    [OverloadResolutionPriority(-1)]
    public static HttpResponseMessage_MatchesProblemDetails_Int_String_String_String_String_CancellationToken_Assertion MatchesProblemDetails<TActual>(
        this IAssertionSource<TActual> source,
        int status,
        string? title,
        string? detail,
        CancellationToken cancellationToken,
        [CallerArgumentExpression(nameof(status))] string? statusExpression = null,
        [CallerArgumentExpression(nameof(title))] string? titleExpression = null,
        [CallerArgumentExpression(nameof(detail))] string? detailExpression = null,
        [CallerArgumentExpression(nameof(cancellationToken))] string? cancellationTokenExpression = null)
        where TActual : HttpResponseMessage
    {
        ArgumentNullException.ThrowIfNull(source);
        source.Context.ExpressionBuilder.Append(".MatchesProblemDetails(").Append(statusExpression)
            .Append(", ").Append(titleExpression)
            .Append(", ").Append(detailExpression)
            .Append(", ").Append(cancellationTokenExpression).Append(')');
        return new HttpResponseMessage_MatchesProblemDetails_Int_String_String_String_String_CancellationToken_Assertion(
            Response(source), status, title, detail, type: null, instance: null, cancellationToken);
    }

    /// <summary>Asserts the response is a valid RFC 7807 ProblemDetails with the expected <paramref name="status"/>,
    /// <paramref name="title"/>, <paramref name="detail"/> and <paramref name="type"/>; <c>instance</c> is not
    /// asserted. The token follows the type.</summary>
    /// <typeparam name="TActual">The type of the response.</typeparam>
    /// <param name="source">The assertion source.</param>
    /// <param name="status">The expected status: both the HTTP status code of the response and the body's
    /// <c>status</c> field must equal it.</param>
    /// <param name="title">The expected <c>title</c> field value, or <see langword="null"/> to skip.</param>
    /// <param name="detail">The expected <c>detail</c> field value, or <see langword="null"/> to skip.</param>
    /// <param name="type">The expected <c>type</c> URI field value, or <see langword="null"/> to skip.</param>
    /// <param name="cancellationToken">Flows to the response-body read.</param>
    /// <param name="statusExpression">The caller's expression for <paramref name="status"/>.</param>
    /// <param name="titleExpression">The caller's expression for <paramref name="title"/>.</param>
    /// <param name="detailExpression">The caller's expression for <paramref name="detail"/>.</param>
    /// <param name="typeExpression">The caller's expression for <paramref name="type"/>.</param>
    /// <param name="cancellationTokenExpression">The caller's expression for <paramref name="cancellationToken"/>.</param>
    /// <returns>The assertion of the full form, with <c>instance</c> not asserted.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    [OverloadResolutionPriority(-1)]
    public static HttpResponseMessage_MatchesProblemDetails_Int_String_String_String_String_CancellationToken_Assertion MatchesProblemDetails<TActual>(
        this IAssertionSource<TActual> source,
        int status,
        string? title,
        string? detail,
        string? type,
        CancellationToken cancellationToken,
        [CallerArgumentExpression(nameof(status))] string? statusExpression = null,
        [CallerArgumentExpression(nameof(title))] string? titleExpression = null,
        [CallerArgumentExpression(nameof(detail))] string? detailExpression = null,
        [CallerArgumentExpression(nameof(type))] string? typeExpression = null,
        [CallerArgumentExpression(nameof(cancellationToken))] string? cancellationTokenExpression = null)
        where TActual : HttpResponseMessage
    {
        ArgumentNullException.ThrowIfNull(source);
        source.Context.ExpressionBuilder.Append(".MatchesProblemDetails(").Append(statusExpression)
            .Append(", ").Append(titleExpression)
            .Append(", ").Append(detailExpression)
            .Append(", ").Append(typeExpression)
            .Append(", ").Append(cancellationTokenExpression).Append(')');
        return new HttpResponseMessage_MatchesProblemDetails_Int_String_String_String_String_CancellationToken_Assertion(
            Response(source), status, title, detail, type, instance: null, cancellationToken);
    }

    /// <summary>Asserts the response is a valid RFC 7807 ValidationProblemDetails with the expected
    /// <paramref name="status"/> and <paramref name="errors"/>; the other fields are not asserted. The token follows the
    /// errors: <c>MatchesValidationProblemDetails(400, errors, ct)</c>.</summary>
    /// <typeparam name="TActual">The type of the response.</typeparam>
    /// <param name="source">The assertion source.</param>
    /// <param name="status">The expected status: both the HTTP status code of the response and the body's
    /// <c>status</c> field must equal it.</param>
    /// <param name="errors">The expected validation errors keyed by field name; a <see langword="null"/> message
    /// array throws <see cref="ArgumentException"/> when the assertion runs.</param>
    /// <param name="cancellationToken">Flows to the response-body read.</param>
    /// <param name="statusExpression">The caller's expression for <paramref name="status"/>.</param>
    /// <param name="errorsExpression">The caller's expression for <paramref name="errors"/>.</param>
    /// <param name="cancellationTokenExpression">The caller's expression for <paramref name="cancellationToken"/>.</param>
    /// <returns>The assertion of the full form, with no field but the status and the errors to assert.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    [OverloadResolutionPriority(-1)]
    public static HttpResponseMessage_MatchesValidationProblemDetails_Int_IReadOnlyDictionaryStringStringArray_String_String_String_String_CancellationToken_Assertion MatchesValidationProblemDetails<TActual>(
        this IAssertionSource<TActual> source,
        int status,
        IReadOnlyDictionary<string, string[]> errors,
        CancellationToken cancellationToken,
        [CallerArgumentExpression(nameof(status))] string? statusExpression = null,
        [CallerArgumentExpression(nameof(errors))] string? errorsExpression = null,
        [CallerArgumentExpression(nameof(cancellationToken))] string? cancellationTokenExpression = null)
        where TActual : HttpResponseMessage
    {
        ArgumentNullException.ThrowIfNull(source);
        source.Context.ExpressionBuilder.Append(".MatchesValidationProblemDetails(").Append(statusExpression)
            .Append(", ").Append(errorsExpression)
            .Append(", ").Append(cancellationTokenExpression).Append(')');
        return new HttpResponseMessage_MatchesValidationProblemDetails_Int_IReadOnlyDictionaryStringStringArray_String_String_String_String_CancellationToken_Assertion(
            Response(source), status, errors, title: null, detail: null, type: null, instance: null, cancellationToken);
    }

    /// <summary>Asserts the response is a valid RFC 7807 ValidationProblemDetails with the expected
    /// <paramref name="status"/>, <paramref name="errors"/> and <paramref name="title"/>; the other fields are not
    /// asserted. The token follows the title.</summary>
    /// <typeparam name="TActual">The type of the response.</typeparam>
    /// <param name="source">The assertion source.</param>
    /// <param name="status">The expected status: both the HTTP status code of the response and the body's
    /// <c>status</c> field must equal it.</param>
    /// <param name="errors">The expected validation errors keyed by field name; a <see langword="null"/> message
    /// array throws <see cref="ArgumentException"/> when the assertion runs.</param>
    /// <param name="title">The expected <c>title</c> field value, or <see langword="null"/> to skip.</param>
    /// <param name="cancellationToken">Flows to the response-body read.</param>
    /// <param name="statusExpression">The caller's expression for <paramref name="status"/>.</param>
    /// <param name="errorsExpression">The caller's expression for <paramref name="errors"/>.</param>
    /// <param name="titleExpression">The caller's expression for <paramref name="title"/>.</param>
    /// <param name="cancellationTokenExpression">The caller's expression for <paramref name="cancellationToken"/>.</param>
    /// <returns>The assertion of the full form, with <c>detail</c>, <c>type</c> and <c>instance</c> not asserted.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    [OverloadResolutionPriority(-1)]
    public static HttpResponseMessage_MatchesValidationProblemDetails_Int_IReadOnlyDictionaryStringStringArray_String_String_String_String_CancellationToken_Assertion MatchesValidationProblemDetails<TActual>(
        this IAssertionSource<TActual> source,
        int status,
        IReadOnlyDictionary<string, string[]> errors,
        string? title,
        CancellationToken cancellationToken,
        [CallerArgumentExpression(nameof(status))] string? statusExpression = null,
        [CallerArgumentExpression(nameof(errors))] string? errorsExpression = null,
        [CallerArgumentExpression(nameof(title))] string? titleExpression = null,
        [CallerArgumentExpression(nameof(cancellationToken))] string? cancellationTokenExpression = null)
        where TActual : HttpResponseMessage
    {
        ArgumentNullException.ThrowIfNull(source);
        source.Context.ExpressionBuilder.Append(".MatchesValidationProblemDetails(").Append(statusExpression)
            .Append(", ").Append(errorsExpression)
            .Append(", ").Append(titleExpression)
            .Append(", ").Append(cancellationTokenExpression).Append(')');
        return new HttpResponseMessage_MatchesValidationProblemDetails_Int_IReadOnlyDictionaryStringStringArray_String_String_String_String_CancellationToken_Assertion(
            Response(source), status, errors, title, detail: null, type: null, instance: null, cancellationToken);
    }

    /// <summary>Asserts the response is a valid RFC 7807 ValidationProblemDetails with the expected
    /// <paramref name="status"/>, <paramref name="errors"/>, <paramref name="title"/> and <paramref name="detail"/>;
    /// <c>type</c> and <c>instance</c> are not asserted. The token follows the detail.</summary>
    /// <typeparam name="TActual">The type of the response.</typeparam>
    /// <param name="source">The assertion source.</param>
    /// <param name="status">The expected status: both the HTTP status code of the response and the body's
    /// <c>status</c> field must equal it.</param>
    /// <param name="errors">The expected validation errors keyed by field name; a <see langword="null"/> message
    /// array throws <see cref="ArgumentException"/> when the assertion runs.</param>
    /// <param name="title">The expected <c>title</c> field value, or <see langword="null"/> to skip.</param>
    /// <param name="detail">The expected <c>detail</c> field value, or <see langword="null"/> to skip.</param>
    /// <param name="cancellationToken">Flows to the response-body read.</param>
    /// <param name="statusExpression">The caller's expression for <paramref name="status"/>.</param>
    /// <param name="errorsExpression">The caller's expression for <paramref name="errors"/>.</param>
    /// <param name="titleExpression">The caller's expression for <paramref name="title"/>.</param>
    /// <param name="detailExpression">The caller's expression for <paramref name="detail"/>.</param>
    /// <param name="cancellationTokenExpression">The caller's expression for <paramref name="cancellationToken"/>.</param>
    /// <returns>The assertion of the full form, with <c>type</c> and <c>instance</c> not asserted.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    [OverloadResolutionPriority(-1)]
    public static HttpResponseMessage_MatchesValidationProblemDetails_Int_IReadOnlyDictionaryStringStringArray_String_String_String_String_CancellationToken_Assertion MatchesValidationProblemDetails<TActual>(
        this IAssertionSource<TActual> source,
        int status,
        IReadOnlyDictionary<string, string[]> errors,
        string? title,
        string? detail,
        CancellationToken cancellationToken,
        [CallerArgumentExpression(nameof(status))] string? statusExpression = null,
        [CallerArgumentExpression(nameof(errors))] string? errorsExpression = null,
        [CallerArgumentExpression(nameof(title))] string? titleExpression = null,
        [CallerArgumentExpression(nameof(detail))] string? detailExpression = null,
        [CallerArgumentExpression(nameof(cancellationToken))] string? cancellationTokenExpression = null)
        where TActual : HttpResponseMessage
    {
        ArgumentNullException.ThrowIfNull(source);
        source.Context.ExpressionBuilder.Append(".MatchesValidationProblemDetails(").Append(statusExpression)
            .Append(", ").Append(errorsExpression)
            .Append(", ").Append(titleExpression)
            .Append(", ").Append(detailExpression)
            .Append(", ").Append(cancellationTokenExpression).Append(')');
        return new HttpResponseMessage_MatchesValidationProblemDetails_Int_IReadOnlyDictionaryStringStringArray_String_String_String_String_CancellationToken_Assertion(
            Response(source), status, errors, title, detail, type: null, instance: null, cancellationToken);
    }

    /// <summary>Asserts the response is a valid RFC 7807 ValidationProblemDetails with the expected
    /// <paramref name="status"/>, <paramref name="errors"/>, <paramref name="title"/>, <paramref name="detail"/> and
    /// <paramref name="type"/>; <c>instance</c> is not asserted. The token follows the type.</summary>
    /// <typeparam name="TActual">The type of the response.</typeparam>
    /// <param name="source">The assertion source.</param>
    /// <param name="status">The expected status: both the HTTP status code of the response and the body's
    /// <c>status</c> field must equal it.</param>
    /// <param name="errors">The expected validation errors keyed by field name; a <see langword="null"/> message
    /// array throws <see cref="ArgumentException"/> when the assertion runs.</param>
    /// <param name="title">The expected <c>title</c> field value, or <see langword="null"/> to skip.</param>
    /// <param name="detail">The expected <c>detail</c> field value, or <see langword="null"/> to skip.</param>
    /// <param name="type">The expected <c>type</c> URI field value, or <see langword="null"/> to skip.</param>
    /// <param name="cancellationToken">Flows to the response-body read.</param>
    /// <param name="statusExpression">The caller's expression for <paramref name="status"/>.</param>
    /// <param name="errorsExpression">The caller's expression for <paramref name="errors"/>.</param>
    /// <param name="titleExpression">The caller's expression for <paramref name="title"/>.</param>
    /// <param name="detailExpression">The caller's expression for <paramref name="detail"/>.</param>
    /// <param name="typeExpression">The caller's expression for <paramref name="type"/>.</param>
    /// <param name="cancellationTokenExpression">The caller's expression for <paramref name="cancellationToken"/>.</param>
    /// <returns>The assertion of the full form, with <c>instance</c> not asserted.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    [OverloadResolutionPriority(-1)]
    public static HttpResponseMessage_MatchesValidationProblemDetails_Int_IReadOnlyDictionaryStringStringArray_String_String_String_String_CancellationToken_Assertion MatchesValidationProblemDetails<TActual>(
        this IAssertionSource<TActual> source,
        int status,
        IReadOnlyDictionary<string, string[]> errors,
        string? title,
        string? detail,
        string? type,
        CancellationToken cancellationToken,
        [CallerArgumentExpression(nameof(status))] string? statusExpression = null,
        [CallerArgumentExpression(nameof(errors))] string? errorsExpression = null,
        [CallerArgumentExpression(nameof(title))] string? titleExpression = null,
        [CallerArgumentExpression(nameof(detail))] string? detailExpression = null,
        [CallerArgumentExpression(nameof(type))] string? typeExpression = null,
        [CallerArgumentExpression(nameof(cancellationToken))] string? cancellationTokenExpression = null)
        where TActual : HttpResponseMessage
    {
        ArgumentNullException.ThrowIfNull(source);
        source.Context.ExpressionBuilder.Append(".MatchesValidationProblemDetails(").Append(statusExpression)
            .Append(", ").Append(errorsExpression)
            .Append(", ").Append(titleExpression)
            .Append(", ").Append(detailExpression)
            .Append(", ").Append(typeExpression)
            .Append(", ").Append(cancellationTokenExpression).Append(')');
        return new HttpResponseMessage_MatchesValidationProblemDetails_Int_IReadOnlyDictionaryStringStringArray_String_String_String_String_CancellationToken_Assertion(
            Response(source), status, errors, title, detail, type, instance: null, cancellationToken);
    }

    /// <summary>The context of <paramref name="source"/> as the context of the response, as TUnit's generated forms
    /// map it for a source of a type derived from <see cref="HttpResponseMessage"/>.</summary>
    /// <typeparam name="TActual">The type of the response.</typeparam>
    /// <param name="source">The assertion source.</param>
    /// <returns>The mapped context.</returns>
    private static AssertionContext<HttpResponseMessage> Response<TActual>(IAssertionSource<TActual> source)
        where TActual : HttpResponseMessage
        => source.Context.Map<HttpResponseMessage>(static x => x);
}
