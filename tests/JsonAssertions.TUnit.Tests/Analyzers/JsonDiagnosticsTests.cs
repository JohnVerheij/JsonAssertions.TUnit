using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using JsonAssertions.Analyzers;
using JsonAssertions.CodeFixes;

namespace JsonAssertions.TUnit.Tests.Analyzers;

/// <summary>Tests of the rules themselves: their severity and help link, the code fix that goes with them, and their
/// place in the two READMEs.</summary>
[Category("Analyzer")]
[Timeout(30_000)]
internal sealed class JsonDiagnosticsTests
{
    /// <summary>The rules: ID, severity, enabled by default, category and a help link to the section of the README.</summary>
    [Test]
    public async Task Descriptors_HaveTheDesignedSeverityAndHelpLink(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await Assert.That(new JsonComparisonAnalyzer().SupportedDiagnostics.Select(static rule =>
            $"{rule.Id} {rule.DefaultSeverity} {rule.IsEnabledByDefault} {rule.Category} {rule.HelpLinkUri}")).IsEquivalentTo(
        [
            "JSONA001 Warning True JsonAssertions https://jsonassertions.dev/#jsona001",
            "JSONA002 Info True JsonAssertions https://jsonassertions.dev/#jsona002",
        ]);
    }

    /// <summary>The code fix fixes every rule.</summary>
    [Test]
    public async Task CodeFix_FixesEveryRule(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await Assert.That(new IsEquivalentJsonToCodeFixProvider().FixableDiagnosticIds)
            .IsEquivalentTo(new JsonComparisonAnalyzer().SupportedDiagnostics.Select(static rule => rule.Id));
    }

    /// <summary>The README has a section for every rule, which the help link points to, and the package README names every
    /// rule.</summary>
    [Test]
    public async Task Readmes_NameEveryRule(CancellationToken cancellationToken)
    {
        var root = RepositoryRoot();
        var readme = await File.ReadAllLinesAsync(Path.Combine(root, "README.md"), cancellationToken);
        var packageReadme = await File.ReadAllTextAsync(Path.Combine(root, "src", "JsonAssertions.TUnit", "README.md"), cancellationToken);
        var sections = readme.Where(static line => line.StartsWith("### JSONA", StringComparison.Ordinal)).Select(static line => line[4..]);
        var ids = new JsonComparisonAnalyzer().SupportedDiagnostics.Select(static rule => rule.Id).ToList();

        using (Assert.Multiple())
        {
            await Assert.That(sections).IsEquivalentTo(ids);
            foreach (var id in ids)
            {
                await Assert.That(packageReadme).Contains(id, StringComparison.Ordinal);
            }
        }
    }

    /// <summary>Gets the root of the repository.</summary>
    /// <returns>The first directory above the test assembly that holds the solution.</returns>
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory.GetFiles("JsonAssertions.TUnit.slnx").Length is 0)
        {
            directory = directory.Parent ?? throw new InvalidOperationException("No JsonAssertions.TUnit.slnx above " + AppContext.BaseDirectory);
        }

        return directory.FullName;
    }
}
