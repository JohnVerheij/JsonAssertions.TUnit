using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace JsonAssertions.Analyzers;

/// <summary>The JSON types of a compilation, resolved once, and what the rules ask about the calls on TUnit's
/// assertions.</summary>
internal sealed class JsonSymbols
{
    /// <summary>The assembly that declares TUnit's own assertions.</summary>
    private const string TUnitAssertionsAssembly = "TUnit.Assertions";

    /// <summary><c>System.Text.Json.Nodes.JsonNode</c>.</summary>
    private readonly INamedTypeSymbol _node;

    /// <summary><c>System.Text.Json.JsonElement</c>.</summary>
    private readonly INamedTypeSymbol? _element;

    /// <summary><c>System.Text.Json.JsonDocument</c>.</summary>
    private readonly INamedTypeSymbol? _document;

    /// <summary><c>System.Text.Json.Nodes.JsonArray</c>.</summary>
    private readonly INamedTypeSymbol? _array;

    /// <summary><c>System.Text.Json.Nodes.JsonObject</c>.</summary>
    private readonly INamedTypeSymbol? _object;

    /// <summary><c>System.Collections.Generic.KeyValuePair</c>, which a <c>JsonObject</c> is a list of.</summary>
    private readonly INamedTypeSymbol? _property;

    /// <summary><c>System.DateTimeOffset</c>.</summary>
    private readonly INamedTypeSymbol? _dateTimeOffset;

    /// <summary>TUnit's <c>Assert</c>.</summary>
    private readonly INamedTypeSymbol? _assert;

    /// <summary>The assembly with .NET's basic types, <c>Task</c> among them.</summary>
    private readonly IAssemblySymbol _runtime;

    /// <summary>TUnit's <c>IAssertionSource</c>, which holds the asserted value.</summary>
    private readonly INamedTypeSymbol? _source;

    /// <summary>The assembly of this package, JsonAssertions.TUnit.</summary>
    private readonly IAssemblySymbol _package;

    /// <summary>Resolves the symbols.</summary>
    /// <param name="compilation">The compilation being analyzed.</param>
    /// <param name="node"><c>JsonNode</c>.</param>
    /// <param name="package">The assembly of this package.</param>
    private JsonSymbols(Compilation compilation, INamedTypeSymbol node, IAssemblySymbol package)
    {
        _node = node;
        _package = package;
        _element = compilation.GetTypeByMetadataName("System.Text.Json.JsonElement");
        _document = compilation.GetTypeByMetadataName("System.Text.Json.JsonDocument");
        _array = compilation.GetTypeByMetadataName("System.Text.Json.Nodes.JsonArray");
        _object = compilation.GetTypeByMetadataName("System.Text.Json.Nodes.JsonObject");
        _property = compilation.GetTypeByMetadataName("System.Collections.Generic.KeyValuePair`2");
        _dateTimeOffset = compilation.GetTypeByMetadataName("System.DateTimeOffset");
        _assert = compilation.GetTypeByMetadataName("TUnit.Assertions.Assert");
        _runtime = compilation.ObjectType.ContainingAssembly;
        _source = compilation.GetTypeByMetadataName("TUnit.Assertions.Core.IAssertionSource`1");
    }

    /// <summary>Resolves the symbols of <paramref name="compilation"/>.</summary>
    /// <param name="compilation">The compilation being analyzed.</param>
    /// <returns>The symbols, or <see langword="null"/> when the compilation cannot call <c>IsEquivalentJsonTo</c>: it does
    /// not reference JsonAssertions.TUnit or System.Text.Json.</returns>
    public static JsonSymbols? Create(Compilation compilation)
        => compilation.GetTypeByMetadataName("JsonAssertions.TUnit.JsonEquivalenceAssertions") is { } assertions
            && compilation.GetTypeByMetadataName("System.Text.Json.Nodes.JsonNode") is { } node
                ? new JsonSymbols(compilation, node, assertions.ContainingAssembly)
                : null;

    /// <summary>Whether two symbols are the same symbol.</summary>
    /// <param name="symbol">The symbol to test.</param>
    /// <param name="expected">The expected symbol.</param>
    /// <returns>Whether they are equal.</returns>
    private static bool Is(ISymbol? symbol, ISymbol? expected) => SymbolEqualityComparer.Default.Equals(symbol, expected);

    /// <summary>Whether <paramref name="type"/> is <c>JsonDocument</c>.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether it is.</returns>
    public bool IsDocument(ITypeSymbol? type) => Is(type, _document);

    /// <summary>Whether <paramref name="type"/> is <c>JsonElement</c> or <c>JsonNode</c>, which declare
    /// <c>DeepEquals</c>.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether it is.</returns>
    public bool DeclaresDeepEquals(ITypeSymbol type) => Is(type, _node) || Is(type, _element);

    /// <summary>Whether a value of <paramref name="type"/> is parsed JSON: a <c>JsonElement</c>, also a nullable one, a
    /// <c>JsonDocument</c>, or a <c>JsonNode</c> or a class derived from it.</summary>
    /// <param name="type">The type, or <see langword="null"/> for a value without one.</param>
    /// <returns>Whether it is.</returns>
    public bool IsParsedJson(ITypeSymbol? type)
    {
        if (type is not null && !Is(type, WithoutNullable(type)))
        {
            return Is(WithoutNullable(type), _element);
        }

        for (var current = type; current is not null; current = current.BaseType)
        {
            if (Is(current, _node) || Is(current, _element) || Is(current, _document))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether <paramref name="type"/> is <c>DateTime</c> or <c>DateTimeOffset</c>, also a nullable one. One moment
    /// has several JSON texts, such as one that ends in <c>Z</c> and one that ends in <c>+00:00</c>.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether it is.</returns>
    private bool IsMoment(ITypeSymbol type)
        => WithoutNullable(type) is var moment && (moment.SpecialType is SpecialType.System_DateTime || Is(moment, _dateTimeOffset));

    /// <summary>Whether an operation makes JSON of a <c>DateTime</c> or a <c>DateTimeOffset</c>: a conversion to
    /// <c>JsonNode</c>, or a call of <c>JsonValue.Create</c>.</summary>
    /// <param name="operation">The operation.</param>
    /// <returns>Whether it does.</returns>
    public bool IsJsonOfAMoment(IOperation operation)
        => IsParsedJson(operation.Type)
            && (operation is IConversionOperation || (operation is IInvocationOperation call && string.Equals(call.TargetMethod.Name, "Create", StringComparison.Ordinal)))
            && operation.ChildOperations.Select(static child => child is IArgumentOperation argument ? argument.Value : child)
                .Any(child => Written(child).Type is { } type && IsMoment(type));

    /// <summary>Whether a member of an assertion is TUnit's or .NET's own. Another one, such as an extension method of the
    /// test, can do anything.</summary>
    /// <param name="member">The member, or <see langword="null"/> for one that does not exist.</param>
    /// <returns>Whether it is.</returns>
    public bool IsLibraryCode(ISymbol? member)
        => Is(member?.ContainingAssembly, _assert!.ContainingAssembly) || Is(member?.ContainingAssembly, _runtime);

    /// <summary>Whether a method is one of this package. A test can have an assertion with the same name.</summary>
    /// <param name="method">The method.</param>
    /// <returns>Whether it is.</returns>
    public bool IsOfThisPackage(IMethodSymbol method) => Is(method.ContainingAssembly, _package);

    /// <summary>Gets the type of the value that a nullable value type holds.</summary>
    /// <param name="type">The type.</param>
    /// <returns>That type, or <paramref name="type"/> itself when it is another one.</returns>
    private static ITypeSymbol WithoutNullable(ITypeSymbol type)
        => type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;

    /// <summary>Whether <paramref name="type"/> is <c>JsonArray</c>, or the list of nodes that <c>Assert.That</c> takes one
    /// as.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether it is.</returns>
    public bool IsArray(ITypeSymbol type) => Is(type, _array) || (ListItem(type) is { } item && Is(item, _node));

    /// <summary>Whether <paramref name="type"/> is <c>JsonObject</c>, or the list of names and nodes that <c>Assert.That</c>
    /// takes one as.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether it is.</returns>
    public bool IsObject(ITypeSymbol type)
        => Is(type, _object)
            || (ListItem(type) is INamedTypeSymbol property
                && Is(property.OriginalDefinition, _property)
                && property.TypeArguments[0].SpecialType is SpecialType.System_String
                && Is(property.TypeArguments[1], _node));

    /// <summary>Gets the type of the items of an <c>IList</c>.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The type of the items, or <see langword="null"/> when <paramref name="type"/> is another type.</returns>
    private static ITypeSymbol? ListItem(ITypeSymbol type)
        => type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IList_T } list
            ? list.TypeArguments[0]
            : null;

    /// <summary>Whether <paramref name="method"/> is one of TUnit's own assertions on any assertion source, all of them
    /// extension methods. Its instance methods assert on a part of the value, such as the item that <c>ItemAt(0)</c>
    /// names, which an assertion of another package does not get.</summary>
    /// <param name="method">The method.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsTUnitAssertion(IMethodSymbol method)
        => method.IsExtensionMethod && string.Equals(method.ContainingAssembly.Name, TUnitAssertionsAssembly, StringComparison.Ordinal);

    /// <summary>Whether <paramref name="call"/> is a call of TUnit's <c>Assert.That</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>Whether it is.</returns>
    public bool IsAssertThat(IInvocationOperation call)
        => string.Equals(call.TargetMethod.Name, "That", StringComparison.Ordinal) && Is(call.TargetMethod.ContainingType, _assert);

    /// <summary>Gets the type of the value that one of TUnit's assertions asserts on.</summary>
    /// <param name="assertion">The extension method.</param>
    /// <returns>The type argument of <c>IAssertionSource</c>, or nothing when the method is not on an assertion
    /// source.</returns>
    public IEnumerable<ITypeSymbol> AssertedTypes(IMethodSymbol assertion)
    {
        var receiver = assertion.Parameters[0].Type;
        return receiver.AllInterfaces.Prepend(receiver).OfType<INamedTypeSymbol>()
            .Where(type => Is(type.OriginalDefinition, _source))
            .Select(static type => type.TypeArguments[0]);
    }

    /// <summary>Gets the argument of <paramref name="call"/> for the parameter at <paramref name="ordinal"/>. The arguments
    /// are in the order they are written, so a named one need not be at that position.</summary>
    /// <param name="call">The call.</param>
    /// <param name="ordinal">The position of the parameter.</param>
    /// <returns>The argument.</returns>
    public static IArgumentOperation Argument(IInvocationOperation call, int ordinal)
        => call.Arguments.First(argument => argument.Parameter!.Ordinal == ordinal);

    /// <summary>Gets the value as it is written, without the conversions the compiler adds.</summary>
    /// <param name="operation">The value.</param>
    /// <returns>The value.</returns>
    public static IOperation Written(IOperation operation)
    {
        while (operation is IConversionOperation { IsImplicit: true } conversion)
        {
            operation = conversion.Operand;
        }

        return operation;
    }

    /// <summary>Whether a value is written as <see langword="null"/> or <see langword="default"/>, which
    /// <c>IsEquivalentJsonTo</c> does not take as a document.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsNullOrDefault(IOperation value)
        => value is IDefaultValueOperation || value.ConstantValue is { HasValue: true, Value: null };
}
