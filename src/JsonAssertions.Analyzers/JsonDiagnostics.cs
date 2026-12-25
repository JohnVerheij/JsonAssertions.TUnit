using Microsoft.CodeAnalysis;

namespace JsonAssertions.Analyzers;

/// <summary>The diagnostics the analyzers report. Their IDs are listed in AnalyzerReleases.Shipped.md.</summary>
internal static class JsonDiagnostics
{
    /// <summary>The ID of <see cref="ParsedJsonComparison"/>, which its code fix names.</summary>
    internal const string ParsedJsonComparisonId = "JSONA001";

    /// <summary>The ID of <see cref="DeepEqualsIsTrue"/>, which its code fix names.</summary>
    internal const string DeepEqualsIsTrueId = "JSONA002";

    /// <summary>The category of every diagnostic.</summary>
    private const string Category = "JsonAssertions";

    /// <summary>The address of the README section of a rule, without the rule's anchor.</summary>
    private const string HelpLinkBase = "https://jsonassertions.dev/#";

    /// <summary><c>IsEqualTo</c> or <c>IsEquivalentTo</c> with parsed JSON on both sides.</summary>
    internal static readonly DiagnosticDescriptor ParsedJsonComparison = new(
        id: ParsedJsonComparisonId,
        title: "Compare parsed JSON with IsEquivalentJsonTo",
        messageFormat: "Use IsEquivalentJsonTo: it compares the JSON content and shows the path of the first difference",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "IsEquivalentJsonTo compares two JSON documents by their content: the order of properties and the notation of numbers do not matter, the order of array items does unless the options ignore it. A failure shows the JSON path of the first difference and both values.",
        helpLinkUri: HelpLinkBase + "jsona001");

    /// <summary><c>IsTrue()</c> on the result of <c>JsonElement.DeepEquals</c> or <c>JsonNode.DeepEquals</c>.</summary>
    internal static readonly DiagnosticDescriptor DeepEqualsIsTrue = new(
        id: DeepEqualsIsTrueId,
        title: "Assert with IsEquivalentJsonTo instead of DeepEquals",
        messageFormat: "Use IsEquivalentJsonTo instead of DeepEquals: its failure shows the path of the first difference",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: "A failure of IsTrue() on the result of DeepEquals says only that it was false. IsEquivalentJsonTo compares the same two JSON values, and its failure shows the JSON path of the first difference and both values.",
        helpLinkUri: HelpLinkBase + "jsona002");
}
