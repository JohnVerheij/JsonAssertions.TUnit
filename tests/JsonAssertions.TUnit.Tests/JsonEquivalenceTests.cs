using System;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using JsonAssertions;

namespace JsonAssertions.TUnit.Tests;

/// <summary>
/// Direct tests for the framework-agnostic <see cref="JsonEquivalence"/> string entry point and the
/// <see cref="JsonEquivalenceOptions"/> guards, which the adapter assertions do not reach (they parse
/// and call the <c>JsonElement</c> overload). Confirms the string overload parses both sides, returns
/// <see langword="null"/> on equivalence, a <see cref="JsonDifference"/> otherwise, and validates its
/// arguments.
/// </summary>
[Category("Smoke")]
[Timeout(5_000)]
internal sealed class JsonEquivalenceTests
{
    [Test]
    public async Task Compare_Strings_Equivalent_ReturnsNull(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var difference = JsonEquivalence.Compare("""{"a":1,"b":2}""", """{"b":2,"a":1}""", new JsonEquivalenceOptions());
        await Assert.That(difference).IsNull();
    }

    [Test]
    public async Task Compare_Strings_Different_ReturnsDifference(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var difference = JsonEquivalence.Compare("""{"a":1}""", """{"a":2}""", new JsonEquivalenceOptions());
        await Assert.That(difference).IsNotNull();
        await Assert.That(difference!.Kind).IsEqualTo(JsonDifferenceKind.Value);
        await Assert.That(difference.Path).IsEqualTo("a");
    }

    [Test]
    public async Task Compare_NullExpected_Throws(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Assert.That(() => JsonEquivalence.Compare(null!, "{}", new JsonEquivalenceOptions()))
            .Throws<ArgumentNullException>();
    }

    [Test]
    public async Task Compare_NullActual_Throws(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Assert.That(() => JsonEquivalence.Compare("{}", null!, new JsonEquivalenceOptions()))
            .Throws<ArgumentNullException>();
    }

    [Test]
    public async Task Compare_NullOptions_Throws(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Assert.That(() => JsonEquivalence.Compare("{}", "{}", null!))
            .Throws<ArgumentNullException>();
    }

    [Test]
    [Arguments(" ")]
    [Arguments("")]
    [Arguments(null)]
    public async Task Options_IgnorePath_NullOrWhitespace_Throws(string? path, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Assert.That(() => new JsonEquivalenceOptions().IgnorePath(path!)).Throws<ArgumentException>();
    }

    [Test]
    public async Task Options_FluentChaining_RecordsState(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var options = new JsonEquivalenceOptions().IgnorePath("a").IgnoreArrayOrder();
        await Assert.That(options.IgnoredPaths).Contains("a");
        await Assert.That(options.IgnoreArrayOrderEnabled).IsTrue();
    }

    /// <summary>A property whose name has a dot or a bracket, or is empty, is not the one that an ignored path leads to, and
    /// neither is what it holds: no path can name it.</summary>
    /// <param name="path">The ignored path.</param>
    /// <param name="nested">A document where the path leads to a value.</param>
    /// <param name="name">The name of the other property.</param>
    /// <param name="value">What that one holds, with <c>#</c> for the value that differs.</param>
    /// <param name="different">The path of the difference.</param>
    /// <param name="ct">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    [Arguments("user.name", "\"user\":{\"name\":1}", "user.name", "#", "user.name")]
    [Arguments("user.name.first", "\"user\":{\"name\":{\"first\":1}}", "user.name", "{\"first\":#}", "user.name.first")]
    [Arguments("lines[0]", "\"lines\":[1]", "lines[0]", "#", "lines[0]")]
    [Arguments("id", "\"id\":1", "", "{\"id\":#}", "id")]
    public async Task IgnoredPath_IsNotAPropertyWithThatName(string path, string nested, string name, string value, string different, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var options = new JsonEquivalenceOptions().IgnorePath(path);

        await Assert.That(JsonEquivalence.Compare(Document("7"), Document("7"), options)).IsNull();
        await Assert.That(JsonEquivalence.Compare(Document("7"), Document("8"), options)).Member(static difference => difference.Path, found => found.IsEqualTo(different));
        await Assert.That(JsonEquivalence.ContainsAll(Document("7"), Document("8"), options)).HasSingleItem();
        await Assert.That(JsonEquivalence.Compare($"{{{nested}}}", Document("7"), options)).Member(static difference => difference.Kind, static kind => kind.IsEqualTo(JsonDifferenceKind.UnexpectedProperty));

        string Document(string number) => $"{{{nested},\"{name}\":{value.Replace("#", number, StringComparison.Ordinal)}}}";
    }

    /// <summary>Elements that are nested deeper than the stack allows give an exception. A stack overflow would end the test
    /// process. The thread has a small stack, so that fewer levels are enough.</summary>
    /// <param name="ignoresArrayOrder">Whether items may be in any order.</param>
    /// <param name="ct">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ElementsDeeperThanTheStack_Throw(bool ignoresArrayOrder, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        const int Levels = 2_000;
        using var document = JsonDocument.Parse(new string('[', Levels) + new string(']', Levels), new JsonDocumentOptions { MaxDepth = Levels });
        var element = document.RootElement;
        var options = ignoresArrayOrder ? new JsonEquivalenceOptions().IgnoreArrayOrder() : new JsonEquivalenceOptions();

        await Assert.That(() => OnASmallStackAsync(() => _ = JsonEquivalence.Compare(element, element, options))).ThrowsExactly<InsufficientExecutionStackException>();
        await Assert.That(() => OnASmallStackAsync(() => _ = JsonEquivalence.ContainsAll(element, element, options))).ThrowsExactly<InsufficientExecutionStackException>();
    }

    /// <summary>A path with more segments than the stack allows gives the same exception, also as an ignored path, which is
    /// looked up before anything is compared.</summary>
    /// <param name="segment">One segment of the path.</param>
    /// <param name="open">The text that opens one level of the document.</param>
    /// <param name="close">The text that closes it.</param>
    /// <param name="ct">The test's token.</param>
    /// <returns>The test.</returns>
    [Test]
    [Arguments("[0]", "[", "]")]
    [Arguments("[*]", "[", "]")]
    [Arguments(".a", "{\"a\":", "}")]
    public async Task PathLongerThanTheStack_Throws(string segment, string open, string close, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        const int Levels = 2_000;
        var path = "$" + Repeat(segment);
        using var document = JsonDocument.Parse($"{Repeat(open)}1{Repeat(close)}", new JsonDocumentOptions { MaxDepth = Levels });
        var element = document.RootElement;
        using var shallow = JsonDocument.Parse("1");
        var other = shallow.RootElement;
        var options = new JsonEquivalenceOptions().IgnorePath(path);

        await Assert.That(() => OnASmallStackAsync(() => _ = JsonPath.ResolveAll(element, path))).ThrowsExactly<InsufficientExecutionStackException>();
        await Assert.That(() => OnASmallStackAsync(() => _ = JsonEquivalence.Compare(other, element, options))).ThrowsExactly<InsufficientExecutionStackException>();
        await Assert.That(() => OnASmallStackAsync(() => _ = JsonEquivalence.ContainsAll(other, element, options))).ThrowsExactly<InsufficientExecutionStackException>();

        static string Repeat(string text) => new StringBuilder(text.Length * Levels).Insert(0, text, Levels).ToString();
    }

    /// <summary>Runs an action on a thread with a stack of 256 KB.</summary>
    /// <param name="action">The action.</param>
    /// <returns>A task that fails with the exception of a stack that is too small.</returns>
    private static Task OnASmallStackAsync(Action action)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        new Thread(Run, maxStackSize: 256 * 1024) { IsBackground = true }.Start();
        return completion.Task;

        void Run()
        {
            try
            {
                action();
                completion.SetResult();
            }
            catch (InsufficientExecutionStackException exception)
            {
                completion.SetException(exception);
            }
        }
    }
}
