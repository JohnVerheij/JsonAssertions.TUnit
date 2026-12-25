using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace JsonAssertions;

/// <summary>Reads a <see cref="JsonNode"/> as the parsed document that the comparisons work on, by way of its JSON
/// text.</summary>
internal static class JsonNodeText
{
    /// <summary>The depth up to which a node is written and read. A reader stops at 64 levels by default, so a deeper node
    /// that was built in code could be written but not read.</summary>
    private const int MaxDepth = 1000;

    /// <summary>Writes accents, quotes and angle brackets as they are, which the default encoder escapes: a failure shows the
    /// text of a node. Characters outside the basic plane, such as emoji, are escaped by both.</summary>
    private static readonly JsonWriterOptions WriterOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, MaxDepth = MaxDepth };

    /// <summary>The options that read what <see cref="WriterOptions"/> writes.</summary>
    private static readonly JsonDocumentOptions ReaderOptions = new() { MaxDepth = MaxDepth };

    /// <summary>Reads a node.</summary>
    /// <param name="node">The node; <see langword="null"/> counts as the JSON value null, as in
    /// <see cref="JsonNode"/> itself.</param>
    /// <returns>The document; the caller disposes it.</returns>
    /// <exception cref="JsonException">The node holds a value that JSON cannot, such as <see cref="double.NaN"/>. The inner
    /// exception is the one that writing it threw.</exception>
    public static JsonDocument Parse(JsonNode? node) => Parse(node, static value => value);

    /// <summary>Reads a value that is taken as a node.</summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="toNode">Gets the node; <see langword="null"/> counts as the JSON value null.</param>
    /// <returns>The document; the caller disposes it.</returns>
    /// <exception cref="JsonException">The value has no JSON text: it holds one that JSON cannot, such as
    /// <see cref="double.NaN"/>, or two properties with one name. The inner exception is the one that writing it
    /// threw.</exception>
    [SuppressMessage("Performance", "MA0045:Do not use blocking calls in a sync method (need to make calling method async)", Justification = "The writer writes to memory, so its Dispose does not block.")]
    public static JsonDocument Parse<TValue>(TValue value, Func<TValue, JsonNode?> toNode)
    {
        var text = new ArrayBufferWriter<byte>();
        try
        {
            using (var writer = new Utf8JsonWriter(text, WriterOptions))
            {
                if (toNode(value) is { } node)
                {
                    node.WriteTo(writer);
                }
                else
                {
                    writer.WriteNullValue();
                }
            }
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or JsonException or NotSupportedException)
        {
            throw new JsonException(exception.Message, exception);
        }

        return JsonDocument.Parse(text.WrittenMemory, ReaderOptions);
    }

    /// <summary>Gets a list of nodes as one node: a <see cref="JsonArray"/> itself, another list as an array of
    /// copies.</summary>
    /// <param name="items">The nodes.</param>
    /// <returns>The array, or <see langword="null"/> for no list.</returns>
    public static JsonNode? ArrayOf(IEnumerable<JsonNode?>? items)
        => items switch
        {
            null => null,
            JsonArray array => array,
            _ => new JsonArray([.. items.Select(static item => item?.DeepClone())]),
        };

    /// <summary>Gets a list of properties as one node: a <see cref="JsonObject"/> itself, another list as an object of
    /// copies.</summary>
    /// <typeparam name="TNode">The type of the values.</typeparam>
    /// <param name="properties">The properties.</param>
    /// <returns>The object, or <see langword="null"/> for no list.</returns>
    /// <exception cref="ArgumentException">Two properties of another list have the same name.</exception>
    public static JsonNode? ObjectOf<TNode>(IList<KeyValuePair<string, TNode>>? properties)
        where TNode : JsonNode?
        => properties switch
        {
            null => null,
            JsonObject node => node,
            _ => new JsonObject(properties.Select(static property => KeyValuePair.Create(property.Key, property.Value?.DeepClone()))),
        };
}
