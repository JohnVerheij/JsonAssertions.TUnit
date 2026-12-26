# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

> *History note:* All version sections were reformatted on 2026-07-05 for one-time
> [CONVENTIONS &sect;CHANGELOG](CONVENTIONS.md) conformance: forbidden sub-headers folded into
> the six Keep a Changelog headers, non-user-facing content removed (internal refactors, test
> counts, coverage numbers, CI and build hygiene, governance churn, roadmap notes), bullets
> kept in past-tense active voice with code-formatted API leads. The nuget.org Release Notes
> tab and the GitHub Release for each shipped version are unchanged. A CI `family-lint` gate
> keeps future sections conforming; each is frozen per Rule 7 once shipped.

## [Unreleased]

## [0.12.0] - 2026-12-26: parsed JSON on both sides, the first analyzers

### Added

- **`IsEquivalentJsonTo`** also asserts on a `JsonNode`, `JsonObject` or `JsonArray`, and also takes the expected document as a `JsonElement` or `JsonNode`, all with the same options and the same failure as the text form. A `null` node is the JSON value `null`.
- **`JSONA001`** (warning, with a code fix): `IsEqualTo` or `IsEquivalentTo` with parsed JSON on both sides. Use `IsEquivalentJsonTo`: it compares the JSON content and shows the path of the first difference. A build that treats warnings as errors fails on the rule until the call is changed or `.editorconfig` gives it another severity.
- **`JSONA002`** (information, with a code fix): `IsTrue()` on the result of `JsonNode.DeepEquals` or `JsonElement.DeepEquals`. `IsEquivalentJsonTo` shows the path of the first difference.

### Fixed

- **`IgnorePath("user.name")`**, and `ScrubPath("user.name")` of `JsonCanonicalizer`, also left out a property whose own name is `user.name`, next to a `user` object with a `name`. No path can name such a property, so now it is compared, or kept. A canonical text in which that value was the scrub token now shows the value itself, and so can the message of a failed comparison: take it out of the JSON first when it must not be in a snapshot or a test report.
- **`IsEquivalentJsonTo` and `ContainsJson` on a `JsonElement`** that was read with a raised `MaxDepth` and is nested thousands of levels deep ended the test process with a stack overflow. They now throw `InsufficientExecutionStackException`, and so do `JsonEquivalence.Compare`, `JsonEquivalence.ContainsAll` and, for a path of thousands of segments, `JsonPath.ResolveAll`.

## [0.11.2] - 2026-12-25: failures keep the exception that caused them

### Changed

- **Docs:** the README and the XML documentation of `TryGetJsonValue<T>` and `TryGetJsonElement` say what a JSON `null` gives: `false` for every `T`, `string` included, and `true` with `JsonValueKind.Null`.
- **`TUnit.Assertions`** and **`TUnit.Core`** minimum versions raised from 1.92.1 to 1.95.10.

### Fixed

- **Every assertion** lost the exception of a source that threw, such as a request that failed in `Assert.That(async () => await client.GetAsync(url, ct)).HasJsonProperty("id", ct)`. The failure named only its type. It is now the inner exception of the failure, so the test output shows its message and stack trace.
- **`RoundtripsCleanlyVia`** and **`HasJsonResponse`** lost the exception of a failed deserialization in the same way: the stack trace now shows a converter that threw.

## [0.11.1] - 2026-12-15: documentation refresh

### Changed

- **Docs:** the `GetJsonElementWhere<T>` examples in the README and the XML documentation use other sample names.

## [0.11.0] - 2026-12-14: try-get and pick-from-array

### Added

- **`TryGetJsonValue<T>`** and **`TryGetJsonElement`** on a JSON `string` and a `JsonElement`: same path grammar and parsing as `GetJsonValue<T>` / `GetJsonElement`, but return `false` when the path does not resolve or the value does not parse; invalid JSON text and a null path still throw, as the `Get` methods do.
- **`GetJsonElementWhere<T>`** on a JSON `string` and a `JsonElement`: returns the first element of the array at `arrayPath` whose `propertyPath` value equals `expected`, or throws with a message that lists every value read at that property (`entries[*].name: ["gateway", "<missing>"]`).

### Changed

- **`TUnit.Assertions`** and **`TUnit.Core`** minimum versions raised from 1.90.6 to 1.92.1. TUnit 1.92.1 fixes `.Or` on an `HttpResponseMessage`, which behaved as `.And`: `Assert.That(response).HasJsonProperty("a", ct).Or.HasJsonProperty("b", ct)` now passes when either property exists.
- **README:** the known issue about `.Or` on an `HttpResponseMessage` is removed.
- **Docs:** `ContainsJson` documents that, with the default options, an expected array matches the same-length prefix of the actual array in order (`{"items":[1,2,3]}` contains `{"items":[1,2]}` but not `{"items":[2,1]}`).

## [0.10.0] - 2026-12-08: the ProblemDetails token without its name

### BREAKING

- **A method group of `MatchesProblemDetails` or `MatchesValidationProblemDetails` in `TUnit.Assertions.Extensions.HttpResponseMessageAssertions` whose delegate type the compiler has to infer** no longer compiles, because the group now holds the shorter forms too (see Added): `var f = HttpResponseMessageAssertions.MatchesProblemDetails<HttpResponseMessage>;` and `var f = Assert.That(response).MatchesProblemDetails;` (CS8917), and the same group assigned to `object` or `Delegate` (CS8917) or cast to `Delegate` (CS0030). Migration: give the delegate type, such as a `Func<...>` with the full form's parameters. A method group with a given delegate type, and one of `JsonAssertions.TUnit.HttpResponseMessageAssertions`, are unaffected.
- **In a project that sets `<LangVersion>` below 13**, where the compiler ignores the overload resolution priority of the shorter forms, a call that both a shorter form and the full form accept is ambiguous (CS0121): a named token after fewer than all four fields, as in `MatchesProblemDetails(400, cancellationToken: ct)` or `MatchesProblemDetails(404, title: "Not found", cancellationToken: ct)`, and a positional `default` for a field, as in `MatchesProblemDetails(400, default)`; the same for `MatchesValidationProblemDetails`. A positional `default` for a field followed by `string` or `null` arguments (literals, constants or variables) that fill a shorter form can also bind that form instead, so the fields after the `default` become caller-expression text and are not asserted: `MatchesProblemDetails(409, default, "Item 42 is sold out", "https://example.com/probs/out-of-stock")`. A .NET 10 or .NET 11 project uses C# 14 or later unless it lowers the version. Migration: use C# 13 or later, or pass every field, with `null` for a field you skip.

### Added

- **`MatchesProblemDetails(status, cancellationToken)`**, **`MatchesProblemDetails(status, title, cancellationToken)`**, **`MatchesProblemDetails(status, title, detail, cancellationToken)`** and **`MatchesProblemDetails(status, title, detail, type, cancellationToken)`** on the assertion chain of an `HttpResponseMessage` take the token right after the last field they pass, so it can be passed without its name: `Assert.That(response).MatchesProblemDetails(400, ct)` in place of `MatchesProblemDetails(400, cancellationToken: ct)`. A direct call of the method in `JsonAssertions.TUnit.HttpResponseMessageAssertions` still takes the named token. Each returns the assertion of the full form with `null` (not asserted) for the fields it leaves out, so it reads and fails as the full form does; only its call line has no empty slot for them: `at Assert.That(problem).MatchesProblemDetails(404, "Not found", ct)`.
- **`MatchesValidationProblemDetails(status, errors, cancellationToken)`**, **`MatchesValidationProblemDetails(status, errors, title, cancellationToken)`**, **`MatchesValidationProblemDetails(status, errors, title, detail, cancellationToken)`** and **`MatchesValidationProblemDetails(status, errors, title, detail, type, cancellationToken)`** do the same for the validation assertion: `Assert.That(response).MatchesValidationProblemDetails(400, errors, ct)`.
- These eight forms are extension methods in `TUnit.Assertions.Extensions.HttpResponseMessageAssertions`, the class TUnit generates the full forms into, with a lower overload resolution priority than the full forms: every call that compiles with 0.9.0 binds the full form as before, and only a call that the full form rejects binds a shorter form. The priority needs C# 13 or later at the call site (see BREAKING for a project that sets a lower `<LangVersion>`).

### Changed

- **`TUnit.Assertions`** and **`TUnit.Core`** minimum versions raised from 1.90.0 to 1.90.6.
- **README:** the entry-point tables and the ProblemDetails cookbook show the token after the last field passed.

## [0.9.0] - 2026-11-30: numeric bounds and a predicate on a parsed value

### BREAKING

- **`HasJsonValueParsableAs<T>(path, cancellationToken)` on an `HttpResponseMessage`, with `default` passed positionally as the token** (`HasJsonValueParsableAs<Guid>("id", default)`, also as a direct call to `HttpResponseMessageAssertions.HasJsonValueParsableAs`), no longer compiles: `default` also converts to the predicate of the new overload, so the call is ambiguous (CS0121). A token variable, a named token and a call without a token are unaffected. Migration: pass `CancellationToken.None`, or name the argument (`cancellationToken: default`).

### Added

- **`HasJsonNumberAtLeast(path, minimum)`** and **`HasJsonNumberGreaterThan(path, exclusiveMinimum)`** assert a lower bound on a JSON number, over a JSON `string`, a `JsonElement`, and an `HttpResponseMessage` (the token follows the bound). The bound is a `long`, so an `int` literal such as `0` binds without a cast. The comparison is exact, by value: no number is rounded to a `double` or a `decimal` first, so a fraction (`-0.5` is below `0`), an integer beyond 2^53 and a literal beyond `double` range (`1e400`) each compare as written. The failure names the bound and the value found (`but found -3`). A JSON string, also one that holds digits, fails as `which is not a JSON number`, and a `[*]` path throws `ArgumentException`, as for the other single-location assertions.
- **`HasJsonValueParsableAs<T>(path, predicate)`** asserts that the value at `path` parses as `T` and that the parsed value satisfies the predicate, for example a `Guid` that is not empty, over a JSON `string`, a `JsonElement`, and an `HttpResponseMessage`. The failure says which step failed: the path, a value that is not a JSON string, a value that does not parse, or a parsed value that does not match, shown with the parsed value (`parsed as Guid 00000000-0000-0000-0000-000000000000, which does not match the predicate`). The parsed value is rendered in the invariant culture: a date or a time in the round-trip format (`2020-01-02T03:04:05.0000000+00:00`), so it shows the fraction and the offset, and a string as a JSON string literal, so an empty text stays visible.
- **`String_HasJsonNumberAtLeast_String_Long_Assertion`**, **`JsonElement_HasJsonNumberAtLeast_String_Long_Assertion`**, **`HttpResponseMessage_HasJsonNumberAtLeast_String_Long_CancellationToken_Assertion`**, **`String_HasJsonNumberGreaterThan_String_Long_Assertion`**, **`JsonElement_HasJsonNumberGreaterThan_String_Long_Assertion`**, **`HttpResponseMessage_HasJsonNumberGreaterThan_String_Long_CancellationToken_Assertion`**, **`String_HasJsonValueParsableAs_String_FuncTBool_Assertion<T>`**, **`JsonElement_HasJsonValueParsableAs_String_FuncTBool_Assertion<T>`** and **`HttpResponseMessage_HasJsonValueParsableAs_String_FuncTBool_CancellationToken_Assertion<T>`** are the public assertion classes TUnit's generator emits for them.

### Changed

- **`TUnit.Assertions`** and **`TUnit.Core`** minimum versions raised from 1.85.0 to 1.90.0, the TUnit version the assertion family builds on. On `net10.0`, TUnit 1.90.0 keeps its OpenTelemetry and ASP.NET Core packages on OpenTelemetry 1.20.x, so a project with one version for all its TUnit packages still gets no .NET 11 packages there.
- **`HasJsonValueParsableAs<T>(path)`** on a value that is not a JSON string now says so (`but found 42, which is not a JSON string`), as the new predicate overload does; 0.8.0 said only `but found 42`.

## [0.8.0] - 2026-11-15: .NET 11, failure-text, truncation and canonicalization fixes

### Added

- **.NET 11 target.** The package now targets `net10.0` and `net11.0`; the public API is identical on both, and each target depends on the same TUnit packages. `System.Text.Json` is the in-box library of the runtime in use.

### Changed

- **`TUnit.Assertions`** and **`TUnit.Core`** minimum versions raised from 1.81.10 to 1.85.0: 1.83.0 is the first TUnit with a `net11.0` asset, and 1.85.0 keeps TUnit's OpenTelemetry and ASP.NET Core packages on OpenTelemetry 1.20.x for `net10.0`, so a project with one version for all its TUnit packages gets no .NET 11 packages there.
- **Target framework policy.** The family now targets every .NET version in Microsoft support instead of the current LTS plus the current STS; `CONVENTIONS.md` describes the policy.
- **README samples.** The samples that a reader could not paste into a test project now show the `using` directives they need: the consumer-authored typed assertion (`System.Text.Json`, `JsonAssertions`, `TUnit.Assertions.Attributes`, `TUnit.Assertions.Core`), the `HasJsonResponse<T>` sample (`System.Net`), the `PostAsJsonAsync` samples (`System.Net.Http.Json`) and the `JsonDocument` samples (`System.Text.Json`).
- **`JsonPath.Resolve`**, **`Exists`** and **`ResolveAll`**, and the `JsonElement` overloads of **`JsonEquivalence.Compare`** and **`ContainsAll`**, now throw `ArgumentException` for a `default(JsonElement)`, which holds no JSON value. Before, `Resolve(default, "$")` was found, and two default elements compared as equivalent. The assertions already failed on a default element and are unchanged. Migration: assign the element before calling.

### Fixed

- **Failure messages** no longer break their line structure on a line break in a value. A property name or path in single quotes (in `resolved as far as`, `did not resolve`, the `differ:` lists, extraction errors, and the `errors.<key>` entry of a ProblemDetails failure) shows a backslash, a carriage return and a line feed as `\\`, `\r` and `\n`. The text a message quotes as found (an exception message, a response body, a deserialized value in `HasJsonResponse`, the sides of a difference) shows a carriage return and a line feed as `\r` and `\n`. A pretty-printed response body now reads on one line.
- **Truncated text** in failure messages (a string value at 60 characters, a body at 256, an equivalence side at 200) no longer cuts a surrogate pair in two, which left a lone surrogate in the message.
- **`IsEquivalentJsonTo`** and **`ContainsJson`** no longer compare an earlier occurrence of a repeated property name against the last one, which made `{"a":1,"a":2}` differ from itself. The last occurrence is the property on both sides, as `JsonElement.TryGetProperty` reads it.
- **`JsonCanonicalizer.Canonicalize`** keeps a repeated property name in document order; the sort was not stable, so the order of the occurrences could change.
- **XML docs** now list the `ArgumentNullException` of the `JsonValueComparison.MatchesAny` overloads and the `JsonExtractionException` that the `JsonElement` overloads of `GetJsonValue<T>`, `GetJsonString` and `GetJsonElement` throw for a `default` element.

## [0.7.0] - 2026-11-09: several paths at once, every value of a list, one failure-message rule, stricter paths and numbers

Minor release. Adds `HasJsonProperties` and `GetJsonValues<T>`, rewrites every failure message to one rule, and makes paths, numbers, ProblemDetails, default elements and cancellation strict, each loudly (a check that passed by accident now fails or throws). Requires TUnit 1.81.10: raise TUnit and this package together.

### BREAKING

- **`HasJsonProperty`**, every other path assertion, the extraction methods, **`JsonPath.Resolve`** / **`Exists`** / **`ResolveAll`**, and `IgnorePath` / `ScrubPath` now throw `ArgumentException` for a malformed path before any navigation, naming the path and the character where it goes wrong. 0.6.2 threw only when resolution reached the bad segment, so a malformed segment after a missing property failed as not found, or passed `DoesNotHaveJsonProperty`. `$.` (which 0.6.2 resolved to the root) and `$.[0]` are now malformed. Migration: fix the path; `$.` becomes `$`, and `$.[0]` becomes `$[0]`.
- **`DoesNotHaveJsonProperty`**, the single-location assertions (`HasJsonValue`, `HasJsonArrayLength`, ...), `GetJsonValue<T>` / `GetJsonString` / `GetJsonElement`, and **`JsonPath.Resolve`** / **`Exists`** now throw `ArgumentException` for the `[*]` wildcard wherever it sits (`JsonPath.ResolveAll` expands it); 0.6.2 let `DoesNotHaveJsonProperty("missing[*]")` pass on `{}`. Migration: "no element has `x`" is `HasJsonValueMatching("items[*]", e => !e.TryGetProperty("x", out _))`.
- **`HasJsonValue`**, **`HasJsonValueOneOf`**, **`JsonValueComparison.Matches`** and **`JsonValueComparison.MatchesAny`** with `int` / `uint` / `long` / `ulong` now match a JSON string only when it holds a JSON integer literal (an optional `-`, then `0` or digits that do not start with `0`); 0.6.2 matched `" 42 "`, `"+42"` and `"042"`. Migration: fix the producer, or use the `string` overload when a padded or signed string is the contract.
- **`MatchesProblemDetails`** and **`MatchesValidationProblemDetails`** now also fail when the HTTP status code is not `status`, as RFC 7807 section 3.1 requires; 0.6.2 passed a 200 response whose body said `"status": 400`. Migration: none for a server that follows RFC 7807; a separate status-code assertion next to it is now redundant.
- **`IsEquivalentJsonTo`**, **`ContainsJson`**, **`JsonEquivalence.Compare`** and **`JsonEquivalence.ContainsAll`** now compare numbers exactly, by value; 0.6.2 rounded through `decimal`, so `1e-30` equaled `0` and `1.00000000000000000000000000001` equaled `1`. An exponent beyond `int` range now compares by value as well (0.6.2 compared the text). Migration: write the expected number as the document holds it; where a tolerance is the contract, exclude the path with `IgnorePath(...)` and assert it with `HasJsonValueMatching(path, e => Math.Abs(e.GetDouble() - expected) < tolerance)`.
- **Every assertion on a `default(JsonElement)`** now fails with `the JsonElement is default: it holds no JSON value`, and the extraction methods throw `JsonExtractionException`; 0.6.2 passed `DoesNotHaveJsonProperty`, `HasJsonProperty("$")` and `HasJsonValueMatching("$", ...)` on it. Migration: assign the element before asserting.
- **Every response assertion and response extraction method** now throws `OperationCanceledException` for a token that is already canceled, also when the body is in memory (0.6.2 asserted it anyway), and a read that the token cancels throws `OperationCanceledException` that carries the token and says so: `The response body read was canceled before the JSON assertion ran.` (`... before the JSON value was read.` for an extraction method). Migration: none for a token that isn't canceled.
- **`HasJsonValue(double)`** and **`HasJsonValueOneOf(double[])`** now throw `ArgumentOutOfRangeException` for a NaN or infinite expected value, which JSON cannot hold, and a literal beyond `double` range (`1e400`) never matches, also in `JsonValueComparison.Matches(double)` and `MatchesAny(double[])`; 0.6.2 passed `HasJsonValue("v", double.PositiveInfinity)` on `1e400`. Migration: use a finite value, or the string overload.

### Added

- **`HasJsonProperties(string[] paths)`** asserts a property exists at each of several paths against one parse of the document, over a JSON `string`, a `JsonElement`, and an `HttpResponseMessage` (body read once; the token follows the paths). The paths take a collection expression (`HasJsonProperties(["user.name", "items[*].id"])`) and are checked before the JSON is read: an empty list, or a null, blank, repeated or malformed path, throws `ArgumentException` naming its index (`paths[1]`). The failure lists every path that does not resolve, in the given order; a `[*]` path names its first failing element and, when it expands to more than one element, how many failed.
- **`String_HasJsonProperties_StringArray_Assertion`**, **`JsonElement_HasJsonProperties_StringArray_Assertion`** and **`HttpResponseMessage_HasJsonProperties_StringArray_CancellationToken_Assertion`** are the public assertion classes TUnit's generator emits for `HasJsonProperties`.
- **`GetJsonValues<T>(path)`** over a JSON `string` and a `JsonElement`, and **`GetJsonValuesAsync<T>(path, cancellationToken)`** on an `HttpResponseMessage`, read every value a `[*]` path expands to, in document order, each parsed as `GetJsonValue<T>` parses one. A path without `[*]` throws `ArgumentException`; an empty array gives an empty list; every element that does not resolve or parse is listed in the `JsonExtractionException` by its concrete path, so no value is dropped silently.

### Changed

- **Every failure message** now follows one rule. The expectation line comes from the assertion's `ExpectationMessage` (`Expected to have a JSON property at path 'user.email'`), the `but` line says only what was found (`but resolved as far as 'user', which has no property 'email'`), names are in single quotes and values are JSON literals, and a value the expectation cannot show follows in parentheses (`found 31 (expected 30.5)`, `found "alice" (candidates: "bob", "carol")`). Equivalence and subset differences show strings escaped and objects or arrays on one line. The texts have no trailing newline, and the numbers the package renders use the invariant culture. Two parts follow the current culture: what TUnit prints into the expectation line itself (a negative integer in `HasJsonValue`, the expected value of `HasJsonResponse`), and the value `HasJsonResponse` deserialized, printed with its own `ToString`. A test that pinned a 0.6 failure text needs its pin updated.
- **`JsonFailureMessage`** public factories (`ParseFailure`, `PropertyNotFound`, `PropertyShouldNotExist`, `ValueMismatch`, `ShapeMismatch`, `ExpectedParseFailure`, `EquivalenceMismatch`, `ContainsMismatch`) now return only the text after `but`; a consumer's own assertion states its expectation in `ExpectationMessage`. `ValueMismatch` and `ShapeMismatch` still take, and null-check, `expectedDescription`, but no longer render it: a custom assertion that relied on that text for its expected part sets `ExpectationMessage` instead, or its failure no longer shows the expected value.
- **`MatchesValidationProblemDetails`** now lists the HTTP status, field and `errors` differences in one list, with only the keys that differ (absent, null, or other messages); 0.6.2 stopped at the first field mismatch and listed matching keys too.
- **`HasJsonValueOneOf`** with an integer type now says when the string it found is not a JSON integer literal, as `HasJsonValue` does.
- **`HasJsonValueMatching`** with `[*]` now names the concrete element that did not resolve or failed the predicate (`'items[1].id' did not resolve: ...`); 0.6.2 named its prefix.
- **`HasJsonTypeInfoFor<T>`** failure call line now reads `.AsJsonContext().HasJsonTypeInfoFor<DateTime>()`; 0.6.2 showed `.HasJsonTypeInfoFor()`.
- **`JsonPathResolution`** equality now also compares, for an index past the end of an array, the array's length (used by the failure text).
- **`TUnit.Assertions`** and **`TUnit.Core`** minimum versions raised from 1.77.0 to 1.81.10.
- **README:** a section comparing the package with TUnit's built-in JSON assertions; a response-bodies section (buffering a body read through its stream or shared by parallel tests, the empty-body text, cancellation); the integer literal grammar and where `GetJsonValue<T>` differs; names that appear twice resolve to their last occurrence; extract before `Assert.Multiple`; and a known issue: `.Or` acts as `.And` on an `HttpResponseMessage` in TUnit, with two workarounds. Every failure sample is copied from the full-message tests.
- **README:** additive changes ship in a minor version, not in any patch.

### Fixed

- **`HasJsonProperty`**, every other path assertion and extraction method, and **`JsonPath`** now address a root property whose name starts with `$` (`$type`, as System.Text.Json writes it for polymorphic types); 0.6.2 threw `ArgumentException` for any `$x` path.
- **Path errors** now name the right cause: an index too large for `int` says it is too large (the maximum is 2147483647), and `..` is named as JSONPath's recursive descent, which is not supported.
- **Every response assertion and response extraction method** now says `the response body is empty` for an empty, absent or already-consumed body, with a hint about `LoadIntoBufferAsync`; 0.6.2 reported it as invalid JSON.
- **Every assertion and extraction on a JSON `string`**, the expected documents of `IsEquivalentJsonTo` and `ContainsJson`, the string overloads of `JsonEquivalence.Compare` and `ContainsAll`, `JsonCanonicalizer`, and the renderer of `JsonRenderers.ReformatJson` now skip one leading byte order mark (U+FEFF, which `Encoding.UTF8.GetString` keeps); 0.6.2 rejected the text as invalid JSON.
- **`HasJsonValue`**, **`HasJsonValueOneOf`** and **`JsonValueComparison`** with `uint` / `ulong` now match the number `-0` as `0`, as the signed overloads already did.
- **`IsEquivalentJsonTo`** and **`ContainsJson`** now compare a number literal with a long run of zeros in time linear in its length; 0.6.2's comparison was quadratic.
- **`JsonFailureMessage.PropertyNotFound`**, **`PropertyShouldNotExist`**, **`ValueMismatch`** and **`ShapeMismatch`** now throw `ArgumentException` naming `resolution` for a resolution of the wrong outcome; 0.6.2 threw `NullReferenceException` or rendered "an undefined value exists".
- **`HasNonEmptyJsonString`** failure now shows the empty string it found (`found ""`); 0.6.2 said "a String".

## [0.6.2] - 2026-11-04: "the list includes these elements" cookbook, SPDX 3.0 SBOM

Patch release. No change to the public API. It fixes how `MatchesValidationProblemDetails` handles a null message array, corrects documentation, embeds an SPDX 3.0 SBOM, and points the package at the project site.

### Changed

- **README:** a cookbook pattern for "the list includes these elements, among others" with `ContainsJson` and `IgnoreArrayOrder()`, the form that replaces a hand-written loop over `EnumerateArray()` on health, status, and listing endpoints.
- **SBOM:** the package embeds an SPDX 3.0 software bill of materials (SPDX 2.2 before), like the other packages of the family.
- **`TUnit.Assertions`** and **`TUnit.Core`** minimum versions raised from 1.58.0 to 1.77.0.
- **Package project URL:** the NuGet package now links to `https://jsonassertions.dev` instead of the GitHub repository.
- **`HasJsonProperty`** and the other path, value, and shape assertions are now documented as available over a JSON `string`, a `JsonElement`, and an `HttpResponseMessage`; the README no longer says every entry point has all three receivers.
- **`IsEquivalentJsonTo`** is now documented as available over a JSON `string` and a `JsonElement` only, and the equivalence and subset heading in the README names the real overloads.
- **`HasJsonResponse`** now says it compares the deserialized value with `object.Equals` instead of "structural equality": use a record whose members have value equality, or override `Equals` on the type.
- **`HasJsonResponse`** now says the failure message includes the body only for an unexpected status (when the body is non-empty) and for an undeserializable body, not for a body that deserializes to a different value.
- **`HasJsonResponse`** README failure sample now shows the text the value-mismatch message actually produces.
- **`MatchesProblemDetails`** README failure sample now shows the text the field-mismatch message actually produces.
- **`HasJsonValueParsableAs<T>`** no longer lists `Uri` as an example, because `Uri` does not implement `IParsable<Uri>`; it now lists `TimeSpan`.
- **`JsonPath`** path errors are now documented exactly: an empty or whitespace path, a leading dot, and a `$` not followed by `.`, `[`, or the end of the path throw `ArgumentException` immediately. On a path without `[*]`, the other malformed shapes throw only when resolution reaches them, so a path that stops resolving earlier fails as not found; `HasJsonProperty` and `HasJsonValueMatching` parse a path containing `[*]` in full first, so a malformed segment throws immediately. `$.` resolves to the root.
- **`HasJsonValue`** now says the `int` / `uint` / `long` / `ulong` overloads need an integer literal in range, so `30.0` and `3e1` do not match `30`, while the `double` overload and `IsEquivalentJsonTo` accept them.
- **`HasJsonProperty`** and the other path assertions now say that only a failure where the path does not resolve renders the `resolved as far as` block; other failures describe what differed.
- **`RoundtripsCleanlyVia`** documentation now says it reports drift between the two serialized forms, a first-pass JSON that fails to deserialize, and a non-null value that deserializes to `null`.
- **`RoundtripsCleanlyVia`** documentation now says that a type reachable from a registered type, such as a property type, gets its `JsonTypeInfo<T>` without a `[JsonSerializable]` of its own; that a derived value held through a base type without polymorphic configuration, or an unregistered type in an `object` property that has a registered base type or interface, is serialized with that contract, so the properties only it declares are not checked; and that an unregistered type with no registered ancestor besides `object`, or an `object` property whose JSON is not `null` when the context does not register `JsonElement`, throws `NotSupportedException`, so the test errors instead of failing. `HasJsonTypeInfoFor` checks registrations. The README round-trip pattern says the same.
- **`ContainsJson`** documentation now says that under `IgnoreArrayOrder()` an unmatched array element is reported as a whole, at its position in the expected array, with no inner path.
- **`JsonFailureMessage`** documentation now counts five public path-family factories (`ParseFailure`, `PropertyNotFound`, `PropertyShouldNotExist`, `ValueMismatch`, `ShapeMismatch`) and names `ExpectedParseFailure`, `EquivalenceMismatch`, and `ContainsMismatch` as the three others.
- **`JsonCanonicalizer`** documentation now shows the `Action<JsonCanonicalizeOptions>` configure callback instead of an options value, and the README status table lists `Canonicalize`.
- **Core types:** the README core-type lists now include `JsonEquivalence`, `JsonCanonicalizer`, and the options and difference types.
- **`GetJsonValue<T>`** documentation now says it parses a JSON string, number, or boolean.
- **`GetJsonValue<T>`** documentation now says an empty or whitespace path, a leading dot, or `$x` throws `ArgumentException`, and a malformed or `[*]` segment throws it only if resolution reaches that segment; otherwise the path is not found and `JsonExtractionException` is thrown.
- **`GetJsonValue<T>`** and the other extraction methods are now described as the only fluent extension methods that extend the receiver instead of the assertion chain.
- **`MatchesProblemDetails`** README and XML no longer call the ASP.NET Core `ProblemDetails` type "BCL" or Apache 2.0; they say it lives in the ASP.NET Core shared framework and that the internal mirror keeps the package free of an ASP.NET Core reference.
- **`JsonPathResolution`** `ResolvedPrefix` documentation now describes the normalized resolved path (no leading `$`) instead of "the full path".
- **`JsonDifference`** documentation no longer says it is always the first difference found.
- **`HttpResponseMessageAssertions`** class remark no longer claims status assertions are out of scope: `HasJsonResponse` checks the HTTP status code as part of its combined assertion.
- **`MatchesProblemDetails`** and **`MatchesValidationProblemDetails`** now say that `status` is compared with the body's `status` field and that the HTTP status code is not checked, so a 200 response whose body has `"status": 400` passes; assert `response.StatusCode` as well when it matters.
- **`DoesNotHaveJsonProperty`** now says it does not expand `[*]`: the wildcard reads as a non-numeric index, so it throws `ArgumentException` when resolution reaches it and the assertion passes when resolution stops earlier (`missing[*]` on `{}`).
- **README:** a missing blank line after the stability list is added.
- **README:** the request body in the snapshot-composition sample is now valid C#.

### Fixed

- **`MatchesValidationProblemDetails`** now fails when the response body has a null message array for a field that the expected `errors` dictionary lists (for example `"errors": { "Name": null }` when `Name` is expected), and the failure message renders it as `null`; fields the dictionary does not list are not checked. A null message array in the expected `errors` dictionary now throws `ArgumentException` that names the field, whatever the response holds. 0.6.1 threw `NullReferenceException` in both cases when the response had the field.

## [0.6.1] - 2026-07-12: document the 0.6.0 traps

Patch release. Documentation only; no API or behavioral change. Everything here comes from migrating a real suite onto 0.6.0, where the two new features landed cleanly but three shapes in the surface misled a reader who was pattern-matching from the rest of the package.

### Changed

- **`ContainsJson`** documentation now carries an explicit warning against folding a volatile value into the expected subset. `ContainsJson` asserts *equality* for every field placed in it: "subset" constrains which fields are checked, not how strictly they are compared. Pinning a duration reading, a server-generated identifier, or a legitimately-varying status therefore asserts more than the contract does, and the test fails on the first run that differs. This is the failure mode a migration onto 0.6.0 walks into, because collapsing a block of per-property checks feels mechanical enough to sweep a volatile field in with the stable ones, turning a presence check into an equality check.
- **`GetJsonValue<T>` / `GetJsonString` / `GetJsonElement`** are now documented as extending the **receiver** rather than the assertion chain, and as living in the `JsonAssertions` namespace, so they need `using JsonAssertions;`. Every other feature auto-imports through `TUnit.Assertions.Extensions`, which trains a reader to reach for `Assert.That(response).GetJsonValueAsync<T>(...)` first: that does not compile, and the resulting `CS1061` never names the missing namespace. The namespace table, the entry-point list, and the cookbook pattern now all show the receiver form.
- **`HasJsonArrayLength`** and the other shape and value assertions now document that only the `HttpResponseMessage` forms take a `CancellationToken` (it flows to the body read; a `string` or `JsonElement` source has nothing to cancel). Passing one on a `JsonElement` reports `CS1929` naming `HttpResponseMessage` as the required receiver, which points at the receiver when the fix is to drop the token.
- **`HasJsonTypeInfoFor<T>`** is now documented as the one assertion in the package that guards a failure class the rest of a suite can miss: a type absent from the `JsonSerializerContext` is not a compile error, and with a reflection fallback in the resolver chain a JIT test run serializes it happily while the published Native-AOT binary throws at runtime.
- **`MatchesProblemDetails`** now documents that it asserts the media type as well as the fields, so a separate content-type test becomes redundant on migration (which a strict analyzer set will flag as duplicate method bodies).

## [0.6.0] - 2026-07-11: JSON subset matching and typed extraction

Minor release. Adds subset (contains) assertions and typed value extraction. Purely additive.

### Added

- **`Assert.That(actual).ContainsJson(expectedSubset)`** asserts that a JSON document contains an expected subset: every property in the expected document must be present in the actual document with an equivalent value (recursively), while the actual document may carry additional properties. This is the subset counterpart of `IsEquivalentJsonTo` (full equality), for the common case where a response carries fields a test does not want to pin. A JSON `string`, a `JsonElement`, and an `HttpResponseMessage` (body read with a flowed `CancellationToken`) are accepted as the actual value; the expected subset is a JSON `string`. Matching is independent of object-property order and number form. An expected array asserts a positional prefix (the actual array may be longer); `IgnoreArrayOrder()` matches expected elements against the actual array as a multiset subset, and `IgnorePath(...)` excludes a path, both through the configure overload. On failure the message lists every missing or mismatched path in one report, each with its category and a rendered view of both sides, so a single run enumerates every field that is wrong.
- **`JsonEquivalence.ContainsAll(expected, actual, options)`** (framework-agnostic core) exposes the subset comparison directly over JSON strings or `JsonElement`s, returning every `JsonDifference` found (empty when the actual document contains the subset). **`JsonFailureMessage.ContainsMismatch(differences)`** renders the multi-difference failure text.
- **`GetJsonValue<T>(path)`**, **`GetJsonString(path)`**, and **`GetJsonElement(path)`** read a typed value out of a JSON document at a path and return it, for a test that needs the value (pulling an id to drive the next request, reading a count to cross-check an array length) rather than an assertion. `GetJsonValue<T>` parses the value as any `IParsable<T>` (`int` / `long` / `bool` / `Guid` / `DateTimeOffset`, ...) from a JSON string or a JSON number literal, using `CultureInfo.InvariantCulture`; `GetJsonElement` returns a detached copy that stays valid after the source document is disposed. Each is available over a JSON `string`, a `JsonElement`, and (as `GetJsonValueAsync` / `GetJsonStringAsync` / `GetJsonElementAsync`) an `HttpResponseMessage`. A failure to resolve the path, convert the value, or parse the source throws **`JsonExtractionException`** with the same path-context message the assertions render, replacing a hand-rolled `JsonDocument.Parse(...).GetProperty(...).GetInt32()` chain and its bare BCL exceptions.

## [0.5.0] - 2026-06-14: structural JSON equivalence

Minor release. Adds whole-document structural equivalence assertions. Purely additive.

### Added

- **`Assert.That(actual).IsEquivalentJsonTo(expected)`** asserts that two JSON documents carry the same values at the same paths. Equivalence ignores object-property order and the lexical form of numbers, so `1`, `1.0`, and `1e0` are equal. Both a JSON `string` and a `JsonElement` are accepted as the actual value; the expected document is a JSON `string`. A configure overload sets options: `IgnorePath("items[*].timestamp")` excludes a path from the comparison (the same path grammar as the other assertions, including the `[*]` wildcard), and `IgnoreArrayOrder()` compares arrays as multisets rather than position by position. On failure the message names the first diverging path, the category of difference, and a rendered view of each side, with container values shown as truncated raw JSON.
- **`JsonEquivalence`** (framework-agnostic core) exposes the comparison directly: `Compare(expected, actual, options)` over JSON strings or `JsonElement`s returns the first `JsonDifference`, or `null` when the documents are equivalent. `JsonEquivalenceOptions`, `JsonDifference`, and `JsonDifferenceKind` are public so the engine is usable outside the assertion path.

## [0.4.2] - 2026-06-05: documentation refresh

Documentation release. No API or behavior change.

### Changed

- Documented the JSON path syntax (dot-separated with `[n]` indices plus the `[*]` wildcard) and why it is a navigable subset rather than JSONPath/JMESPath.

## [0.4.1] - 2026-06-04: document the `[*]` wildcard empty-array and index-scoped caveats

Documentation patch. No code, public API, or behavior change.

### Changed

- `[*]` wildcard path syntax: documented the **empty-array footgun** in the root and packed READMEs. `[*].id` passes vacuously on an empty array (correct "for all" semantics) while `[0].id` fails on one, so a naive `[0]` to `[*]` migration silently drops the implicit non-emptiness check; the notes tell readers to pair `[*]` with `HasNonEmptyJsonArray(...)` when emptiness should fail the test.
- `[*]` wildcard path syntax: documented the **index-scoped caveat** in the root and packed READMEs. Wildcards fit existence and genuinely-uniform value checks only; an element-specific value check (for example `HasJsonValue("items[2].id", 2)`) must stay index-scoped rather than become `[*]`.

## [0.4.0] - 2026-06-03: `[*]` wildcard array paths, structural JSON canonicalizer

Feature release. Adds the `[*]` wildcard path segment so array-element assertions check every element (`HasJsonProperty("[*].id")`, `HasJsonValueMatching("[*].isStarted", ...)`) rather than only index `[0]`, turning a weak first-element check into an all-element check. Also adds `JsonCanonicalizer.Canonicalize`, a typeless structural canonicalizer (sorted keys, stable indent, all fields preserved so new fields surface) with JSON-path scrubbing of volatile values, for composing JSON snapshots with a sibling snapshot package's normalizer hook.

### Added

- **`[*]` wildcard path segment** on `HasJsonProperty` and `HasJsonValueMatching` (backed by the new `JsonPath.ResolveAll` core): `[*]` matches every element of the array it targets, so `HasJsonProperty("[*].id")` requires every element to carry `id`, and `HasJsonValueMatching("[*].isStarted", v => ...)` runs the predicate on each. Nested and multiple wildcards compose (`cycles[*].cycleId`, `[*].tags[*]`). An empty array passes vacuously (a "for all" over an empty set; pair with a non-empty-array assertion when emptiness must fail); a failure names which element failed by its concrete index. `JsonPath.ContainsWildcard(path)` reports whether a path uses the wildcard.
- **`JsonCanonicalizer.Canonicalize(string json, Action<JsonCanonicalizeOptions> configure)`** produces a deterministic structural canonical form: object keys sorted ordinally, two-space indentation, LF line endings, relaxed escaping, and every value preserved (so an added or removed field surfaces as a text diff). `JsonCanonicalizeOptions.ScrubPath(path)` replaces the value at a JSON path (wildcards supported) with a stable token (default `<scrubbed>`, overridable via `WithScrubToken`). Unlike the typed `JsonRenderers.ReformatJson<T>`, this needs no `JsonSerializerContext` and keeps unknown properties, which is what makes it suitable for pinning a whole response shape as a snapshot baseline. Composes with a snapshot library's normalizer hook at the consumer's call site, so neither package depends on the other.
- **`int` / `uint` / `long` / `ulong` overloads of `HasJsonValue` and `HasJsonValueOneOf`** on a JSON `string`, a `JsonElement`, and an `HttpResponseMessage`. Each integer overload matches the value whether the JSON encodes it as a *number* or as a numeric *string* (parsed with `CultureInfo.InvariantCulture`), because the encoding depends on the serializer: System.Text.Json writes integers as JSON numbers, while Protobuf's `JsonFormatter` can emit them as JSON strings and serializes `int64` / `uint64` as strings to avoid the 53-bit precision loss a JSON number would incur. A consumer whose payload carries 64-bit fields (for example a 128-bit id split into `high` / `low` halves) as JSON strings could not match them with the `double` overload and had to fall back to the `string` overload; the typed overloads remove that trap by accepting both encodings. A bare `int` literal binds to the `int` overload, so `HasJsonValue("user.age", 30)` matches the JSON number exactly; use the `L` / `UL` suffix (`HasJsonValue("guid.high", 123456789012345L)`) for 64-bit values, and a collection-expression literal for the one-of form (`HasJsonValueOneOf("message.sequence", [100L, 200L])`). A passing value is an exact integer in range; a fractional number, an out-of-range number, or a non-numeric string fails. The `double` overload is unchanged and matches a JSON number only.
- **`JsonValueComparison.Matches` / `MatchesAny` primitives for `int`, `uint`, `long`, and `ulong`** in the `JsonAssertions` core. Each reads the element as an exact integer from either a JSON number (via `TryGetInt32` / `TryGetUInt32` / `TryGetInt64` / `TryGetUInt64`, so a fractional or out-of-range number returns `false`) or a numeric JSON string parsed with `CultureInfo.InvariantCulture`. A kind or parse mismatch returns `false` rather than throwing, matching the existing `Matches` / `MatchesAny` contract.

## [0.3.0] - 2026-05-17: AOT-context regression assertions, HTTP-response JSON and RFC 7807 ProblemDetails, a canonicalizing JSON renderer for snapshot composition, plus a public failure-message extension point

### Added

- Added **`RoundtripsCleanlyVia<T>(this T value, JsonTypeInfo<T> jsonTypeInfo)`** as an extension method on any value `T`, asserting the value serializes via the supplied `JsonTypeInfo<T>`, deserializes back, and re-serializes to a byte-identical JSON string. Catches the common "added a property and forgot to update the `JsonSerializerContext`" regression class at CI time. AOT-clean; failure messages render both serialized strings side-by-side for diagnosis.
- Added **`HasJsonTypeInfoFor<T>()` and the `AsJsonContext()` bridge** on `IAssertionSource<TContext>` where `TContext : JsonSerializerContext`. The leaf assertion asserts the underlying context registers a `JsonTypeInfo<T>` for `T`, catching the "added a domain type but forgot the `[JsonSerializable(typeof(NewType))]`" regression class. The educational-demand AOT-moat companion to `RoundtripsCleanlyVia`: where that assertion verifies a value round-trips cleanly through a typed context, `HasJsonTypeInfoFor` verifies the context knows about the type at all. The bridge extension `AsJsonContext()` produces an `IJsonContextAssertionSource` with the context viewed at the `JsonSerializerContext` base, keeping the call site to a single explicit type argument despite the receiver's concrete subtype (`await Assert.That(MyContext.Default).AsJsonContext().HasJsonTypeInfoFor<MyDto>()`). The pattern works around the C# partial-generic-inference limit via an internal upcast adapter; AOT-clean (one O(1) lookup against the context's type registry; no reflection).
- Added **`HasJsonResponse<T>(HttpStatusCode, JsonTypeInfo<T>, T expected, CancellationToken)`** on `HttpResponseMessage`, combining HTTP status + AOT-clean deserialization + structural-equality in one chain. Collapses the common `response.EnsureSuccessStatusCode() + body-read + Deserialize + AreEqual` 4-6-line pattern into a single fluent call. The supplied `JsonTypeInfo<T>` is the source-generated entry from the consumer's `JsonSerializerContext`; no runtime reflection. Failure messages include the response body (truncated at 256 chars) so the diagnostic surfaces the structured-error shape for non-200 responses and the actual JSON shape for deserialization failures. Status-only and predicate overloads deferred pending consumer demand.
- Added **`MatchesProblemDetails(int status, string? title, string? detail, string? type, string? instance, CancellationToken)`** on `HttpResponseMessage`, asserting the response is a valid RFC 7807 ProblemDetails (Content-Type `application/problem+json`, deserializable shape) and that each specified field matches. Unspecified fields skip (pass `null`). Deserializes via an internal `ProblemDetailsMirror` so the production package stays MIT-clean (no `Microsoft.AspNetCore.Mvc.Abstractions` Apache 2.0 dep) and AOT-clean via STJ source-gen. Mismatched fields report in a single failure message with expected-vs-got pairs. RFC 7807 section 3.2 extension members are captured by the mirror's `[JsonExtensionData]` dictionary so they survive deserialization; a future `WithExtension(name, value)` chain method may expose the assertion surface.
- Added **`MatchesValidationProblemDetails(int status, IReadOnlyDictionary<string, string[]> errors, string? title, string? detail, string? type, string? instance, CancellationToken)`** on `HttpResponseMessage`. Same shape as `MatchesProblemDetails` plus the ASP.NET Core ValidationProblemDetails `errors` dictionary mapping field names to validation messages. Every key in the supplied `errors` dictionary must appear in the response with matching values.
- Added **`JsonRenderers.ReformatJson<T>(JsonTypeInfo<T>)`** in the `JsonAssertions` core namespace as a static factory returning `Func<string, string>` that canonicalizes a JSON string via the consumer's `JsonSerializerContext` (deserialize then re-serialize through the supplied `JsonTypeInfo<T>`). Composes with `SnapshotAssertions.TUnit`'s `MatchesSnapshot(Func<>)` overload at the consumer's call site without coupling the packages (per CONVENTIONS.md v0.6 cross-package references rule). Two-step composition for HTTP responses: async read body in test, then sync canonicalize + snapshot. AOT-clean by construction.
- Promoted **`JsonFailureMessage` static class** in the `JsonAssertions` core namespace from `internal` to `public`. Exposes a curated subset of failure-message factory methods as the v0.3.0+ extension point for consumer-authored typed JSON assertions: `ParseFailure(JsonException)`, `PropertyNotFound(string path, JsonPathResolution)`, `PropertyShouldNotExist(string path, JsonPathResolution)`, `ValueMismatch(string path, JsonPathResolution, string expectedDescription)`, `ShapeMismatch(string path, JsonPathResolution, string expectedDescription)`. Consumers writing their own typed assertions can compose these factories to produce failure messages that match the package's diagnostic style. Mirrors the `MathAssertions.MathFailureMessage` pattern in the sibling package. HTTP-response, ProblemDetails, and roundtrip-specific factories remain `internal` - context-bound to their specific assertions, no extension value.

### Changed

- Changed **`RoundtripsCleanlyVia<T>`** to accept `null` payloads. A null value legitimately survives the round-trip through STJ (`null` -> `"null"` -> `null`); the previous early-rejection branch was removed. A non-null value that deserializes back to null (serializer corruption) still fails via the dedicated diagnostic.

### Fixed

- Fixed **`MatchesProblemDetails`** and **`MatchesValidationProblemDetails`** content-type comparison to be case-insensitive (RFC 9110 section 8.3.2 media-type tokens). A response with `Application/Problem+Json` or any other case variant now correctly satisfies the RFC 7807 content-type check, where the previous ordinal comparison required exact `application/problem+json`.

## [0.2.0] - 2026-05-15: Array-indexed paths, root-self, boolean / non-empty-string / matching / one-of / parsable-as<T> assertions

### Added

- **Array-indexed path segments.** `JsonPath.Resolve(element, "items[0].name")` navigates `items` (object property) then index 0 (array element) then `name` (object property). Indices are zero-based, non-negative integers in `[N]` brackets. Mixed property + index segments compose freely (`objects[0].entries[1].id`). Closes the #1 friction surfaced by the v0.1.0 adoption survey.
- **`$` JSONPath root-self.** `JsonPath.Resolve(element, "$")` resolves to the supplied element itself. `$.user.name` is equivalent to `user.name`; `$[0]` is equivalent to `[0]`. A bare `[0]` against a root array also works without the `$` prefix. Closes the "no path to assert root-array shape" gap surfaced by the v0.1.0 adoption survey.
- **`HasNonEmptyJsonString(path)`** on `string` and `JsonElement` (and `HttpResponseMessage` for the async HTTP entry point). Asserts the value at `path` is a JSON string of non-zero length. A non-string kind or an empty `""` string fails.
- **`HasJsonBoolean(path)`** on `string`, `JsonElement`, and `HttpResponseMessage`. Asserts the value at `path` is a JSON boolean (either `true` or `false`). `JsonValueKind.True` and `.False` are distinct kinds, so this is the discoverable form of "this field is a bool, either value" that `HasJsonValueKind` alone cannot express.
- **`HasJsonValueMatching(path, Func<JsonElement, bool> predicate)`** on `string`, `JsonElement`, and `HttpResponseMessage`. Asserts the value at `path` satisfies a consumer-supplied predicate. Covers the ~1/4 of value assertions that are not exact-equality (numeric inequalities, complex shape checks).
- **`HasJsonValueOneOf(path, string[])`** and **`HasJsonValueOneOf(path, double[])`** on `string`, `JsonElement`, and `HttpResponseMessage`. The discoverable form for "value is one of {Healthy, Degraded, Unhealthy}" or "code is one of {200, 503, 504}". Callers pass a C# 12 collection-expression literal: `HasJsonValueOneOf("status", ["Healthy", "Degraded"])`.
- **`HasJsonValueParsableAs<T>(path) where T : IParsable<T>`** on `string`, `JsonElement`, and `HttpResponseMessage`. Asserts the value at `path` is a JSON string whose text parses as `T` via `T.TryParse(value, CultureInfo.InvariantCulture, out _)`. Covers the "value parses as `Guid` / `DateTimeOffset` / `Uri`" pattern without committing to a particular parser per call site.
- **`JsonShape.IsNonEmptyString(JsonElement)`** and **`JsonShape.IsBoolean(JsonElement)`** framework-agnostic predicates in the `JsonAssertions` core, matching the family pattern (core predicate + TUnit-adapter assertion).
- **`JsonValueComparison.MatchesAny(JsonElement, string[])`** and **`JsonValueComparison.MatchesAny(JsonElement, double[])`** framework-agnostic comparison primitives in the `JsonAssertions` core.

### Changed

- **`JsonPath.Resolve` failure-point context for array failures.** An out-of-range index on an array, or an index access on a non-array, now surfaces in `FailedSegment` as `[N]` (matching the resolved-prefix syntax) and renders a tailored reason line in the failure message: `no element at index [N] on "items"` for an array out-of-range; `cannot index [N]: "user" is an Object, not an array` for an index access on a non-array.

## [0.1.0] - 2026-05-14: Value-at-path and shape assertions, an HTTP entry point, and path-context diagnostics

The first feature release. 0.1.0 turns the 0.0.1 skeleton into a real assertion surface: value-at-path assertions, shape assertions (array length, non-empty / empty array, value kind), and a first-class `HttpResponseMessage` entry point. Every assertion's failure message is rebuilt to say *where* on the path resolution stopped. That path-context diagnostic is the load-bearing reason this is a package rather than a hand-rolled `TryGetProperty(...).IsTrue()` helper.

### Added

- **`JsonPath.Resolve(JsonElement, string)`** returns a `JsonPathResolution` that carries the resolved element on success, and the failure-point context on failure: how far the path resolved (`ResolvedPrefix`), which segment could not be resolved (`FailedSegment`), and the `JsonValueKind` of the element that blocked it (`ContainerKind`, which distinguishes "the object has no such property" from "the path tried to read a property off a non-object").
- **`JsonPathResolution`** readonly record struct carrying that outcome.
- **`JsonValueComparison.Matches`** overloads for `string`, `bool`, and `double` (numeric) expected values. A kind mismatch returns `false` rather than throwing, so a caller can render a "found a String, expected a Number" diagnostic. Named `JsonValueComparison` rather than `JsonValue` to avoid colliding with `System.Text.Json.Nodes.JsonValue`.
- **`JsonShape`** shape predicates: `IsKind`, `IsArrayOfLength`, `IsNonEmptyArray`, `IsEmptyArray`. Kind mismatches return `false` rather than throwing.
- **`HasJsonValue(path, expected)`** asserts the value at a dot-separated path. Overloads accept a `string`, a `bool`, or a number (`double`; `int` and `long` literals widen at the call site), over both a JSON `string` and a `JsonElement`.
- **Shape assertions** `HasJsonArrayLength(path, length)`, `HasNonEmptyJsonArray(path)`, `HasEmptyJsonArray(path)`, and `HasJsonValueKind(path, kind)`, over both a JSON `string` and a `JsonElement`. On failure the message shows the found shape (an array reports its length; any other kind reports its kind).
- **`HttpResponseMessage` entry point.** Every property / value / shape assertion is also available directly on an `HttpResponseMessage`: the response body is read as text and the assertion runs against it, so a test can write `await Assert.That(response).HasJsonProperty("user.name", ct)` without a separate read-and-parse step. The methods are asynchronous and take an optional `CancellationToken` (default `CancellationToken.None`) that flows to the body read; the body covers only the JSON payload (status-code assertions are out of scope).
- **Malformed JSON now fails the assertion** with an explained message ("the asserted value to be parseable JSON / but parsing failed: ...") rather than escaping as a raw `JsonException`. This applies to every JSON-`string` and `HttpResponseMessage` overload. A body that cannot be parsed does not vacuously satisfy `DoesNotHaveJsonProperty`.

### Changed

- **`HasJsonProperty` / `DoesNotHaveJsonProperty` now return `AssertionResult` instead of `bool`.** On failure they render a path-context block: `resolved as far as:` (the longest prefix that resolved) followed by a reason line. The generated TUnit chain extensions (`Assert.That(json).HasJsonProperty(path)`) are unaffected at the chain-syntax level. `JsonPath.Exists` (the `bool`-returning core shorthand) is unchanged.
- **TUnit dependency bumped `1.44.0` -> `1.44.39`.** The 1.44.39 release fixes the `[GenerateAssertion]` source generator emitting an invalid `= null` default for value-type optional parameters, which lets the `HttpResponseMessage` overloads take an optional `CancellationToken ct = default` in line with the family `CancellationToken`-plumbing convention.

## [0.0.1] - 2026-05-14: Initial preview, skeleton release establishing repository, package identifier, and quality bar

First public release. One package: `JsonAssertions.TUnit`, a TUnit-native JSON assertion library built on `System.Text.Json`. .NET 10, AOT-compatible, trimmable, no runtime reflection in the assertion path.

The 0.0.1 scope is intentionally narrow. The release exists to establish the repository, claim the `JsonAssertions.TUnit` package identifier on nuget.org, and lock the API style and quality bar before the wider catalog ships at 0.1.0. Consumers needing the full v0.1.0 surface can install 0.0.1 to lock the dependency relationship and watch the CHANGELOG.

### Added

- `JsonPath.Exists(JsonElement, string)`: navigates a dot-separated property path from a `JsonElement` and reports whether a property exists at it. A leading `$.` JSONPath-style root prefix is accepted and ignored. A path that traverses a non-object value resolves to "not found" rather than throwing. An empty path, a whitespace path, or a path with an empty segment throws `ArgumentException`.
- `HasJsonProperty(path)`: fluent entry point asserting a property exists at the dot-separated `path`, generated via TUnit's `[GenerateAssertion]`. Available on a JSON `string` and on a `System.Text.Json.JsonElement`.
- `DoesNotHaveJsonProperty(path)`: the negative form, asserting no property exists at the path. Available on the same two input types.

Both namespaces ship in the single `JsonAssertions.TUnit` assembly. The two-namespace split keeps the same consumer feel as the rest of the assertion family (a framework-agnostic core plus a TUnit adapter) and future-proofs a package split if the bare `JsonAssertions` identifier ever becomes available.

[unreleased]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.12.0...HEAD
[0.12.0]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.11.2...v0.12.0
[0.11.2]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.11.1...v0.11.2
[0.11.1]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.11.0...v0.11.1
[0.11.0]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.10.0...v0.11.0
[0.10.0]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.9.0...v0.10.0
[0.9.0]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.8.0...v0.9.0
[0.8.0]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.7.0...v0.8.0
[0.7.0]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.6.2...v0.7.0
[0.6.2]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.6.1...v0.6.2
[0.6.1]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.6.0...v0.6.1
[0.6.0]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.5.0...v0.6.0
[0.5.0]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.4.2...v0.5.0
[0.4.2]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.4.1...v0.4.2
[0.4.1]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.4.0...v0.4.1
[0.4.0]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.3.0...v0.4.0
[0.3.0]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.2.0...v0.3.0
[0.2.0]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/JohnVerheij/JsonAssertions.TUnit/compare/v0.0.1...v0.1.0
[0.0.1]: https://github.com/JohnVerheij/JsonAssertions.TUnit/releases/tag/v0.0.1
