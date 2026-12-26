using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace JsonAssertions.Analyzers;

/// <summary>
/// Reports the comparisons of parsed JSON that <c>IsEquivalentJsonTo</c> makes clearer: <c>JSONA001</c> on TUnit's
/// <c>IsEqualTo</c> and <c>IsEquivalentTo</c>, and <c>JSONA002</c> on <c>IsTrue()</c> after <c>DeepEquals</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class JsonComparisonAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [JsonDiagnostics.ParsedJsonComparison, JsonDiagnostics.DeepEqualsIsTrue];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static start =>
        {
            if (JsonSymbols.Create(start.Compilation) is { } symbols)
            {
                var comparisons = new Comparisons(symbols);
                start.RegisterOperationAction(operation => _ = operation.Operation.Accept(comparisons, operation), OperationKind.Invocation);
            }
        });
    }

    /// <summary>Reports the calls that one of the rules is about.</summary>
    /// <param name="symbols">The JSON types.</param>
    private sealed class Comparisons(JsonSymbols symbols) : OperationVisitor<OperationAnalysisContext, object?>
    {
        /// <summary>Reports a comparison at the name of the method, and a check of <c>DeepEquals</c> as a whole.</summary>
        /// <param name="operation">The call.</param>
        /// <param name="argument">The context of the call.</param>
        /// <returns><see langword="null"/>.</returns>
        public override object? VisitInvocation(IInvocationOperation operation, OperationAnalysisContext argument)
        {
            if (ParsedJsonComparison.Read(operation, symbols) is not null)
            {
                var name = operation.Syntax is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member } ? member.Name : operation.Syntax;
                argument.ReportDiagnostic(Diagnostic.Create(JsonDiagnostics.ParsedJsonComparison, name.GetLocation()));
            }
            else if (DeepEqualsAssertion.Read(operation, symbols) is not null)
            {
                argument.ReportDiagnostic(Diagnostic.Create(JsonDiagnostics.DeepEqualsIsTrue, operation.Syntax.GetLocation()));
            }

            return null;
        }
    }
}
