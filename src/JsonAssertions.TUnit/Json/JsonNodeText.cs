using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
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
    public static JsonDocument Parse(JsonNode? node) => Parse(node, WriteNode);

    /// <summary>Reads a value that is made of nodes.</summary>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="value">The value.</param>
    /// <param name="write">Writes the value.</param>
    /// <returns>The document; the caller disposes it.</returns>
    /// <exception cref="JsonException">The value has no JSON text: it holds one that JSON cannot, such as
    /// <see cref="double.NaN"/>, or two properties with one name. The inner exception is the one that writing it
    /// threw.</exception>
    [SuppressMessage("Performance", "MA0045:Do not use blocking calls in a sync method (need to make calling method async)", Justification = "The writer writes to memory, so its Dispose does not block.")]
    public static JsonDocument Parse<TValue>(TValue value, Action<Utf8JsonWriter, TValue> write)
    {
        var text = new ArrayBufferWriter<byte>();
        try
        {
            using (var writer = new Utf8JsonWriter(text, WriterOptions))
            {
                write(writer, value);
            }
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or JsonException or NotSupportedException)
        {
            throw new JsonException(exception.Message, exception);
        }

        return JsonDocument.Parse(text.WrittenMemory, ReaderOptions);
    }

    /// <summary>Writes a list of nodes as a JSON array.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="items">The nodes; <see langword="null"/> counts as the JSON value null.</param>
    public static void WriteArray(Utf8JsonWriter writer, IEnumerable<JsonNode?>? items)
    {
        switch (items)
        {
            case null:
                writer.WriteNullValue();
                break;
            case JsonArray array:
                array.WriteTo(writer);
                break;
            default:
                writer.WriteStartArray();
                foreach (var item in items)
                {
                    WriteNode(writer, item);
                }

                writer.WriteEndArray();
                break;
        }
    }

    /// <summary>Writes a list of properties as a JSON object.</summary>
    /// <typeparam name="TNode">The type of the values.</typeparam>
    /// <param name="writer">The writer.</param>
    /// <param name="properties">The properties; <see langword="null"/> counts as the JSON value null.</param>
    /// <exception cref="InvalidOperationException">Two properties have the same name.</exception>
    public static void WriteObject<TNode>(Utf8JsonWriter writer, IList<KeyValuePair<string, TNode>>? properties)
        where TNode : JsonNode?
    {
        switch (properties)
        {
            case null:
                writer.WriteNullValue();
                break;
            case JsonObject node:
                node.WriteTo(writer);
                break;
            default:
                writer.WriteStartObject();
                WriteProperties(writer, properties);
                writer.WriteEndObject();
                break;
        }
    }

    /// <summary>Writes the properties of a list.</summary>
    /// <typeparam name="TNode">The type of the values.</typeparam>
    /// <param name="writer">The writer, inside an object.</param>
    /// <param name="properties">The properties.</param>
    /// <exception cref="InvalidOperationException">Two properties have the same name.</exception>
    private static void WriteProperties<TNode>(Utf8JsonWriter writer, IList<KeyValuePair<string, TNode>> properties)
        where TNode : JsonNode?
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (name, value) in properties)
        {
            if (!names.Add(name))
            {
                throw new InvalidOperationException($"The property '{name}' is in the list more than once.");
            }

            writer.WritePropertyName(name);
            WriteNode(writer, value);
        }
    }

    /// <summary>Writes a node.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="node">The node; <see langword="null"/> counts as the JSON value null.</param>
    private static void WriteNode(Utf8JsonWriter writer, JsonNode? node)
    {
        if (node is null)
        {
            writer.WriteNullValue();
        }
        else
        {
            node.WriteTo(writer);
        }
    }
}
