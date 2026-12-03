using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text.Json;

namespace Minimal.Mvvm.Serialization;

/// <summary>
/// Provides methods for serializing and deserializing object state as JSON.
/// </summary>
public static class JsonObjectStateSerializer
{
    private static readonly JsonDocumentOptions s_documentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
    };

    /// <summary>
    /// Deserializes JSON object properties and assigns their values to the specified target.
    /// </summary>
    /// <param name="json">The JSON string containing the object state.</param>
    /// <param name="target">The object whose properties receive the deserialized values.</param>
    /// <param name="options">Options for JSON deserialization.</param>
    /// <returns>
    /// A dictionary containing properties the target does not define or cannot set, or <see langword="null"/>
    /// if every property was assigned.
    /// </returns>
    /// <remarks>
    /// A read-only property is not a part of the saved state: it is reported back as additional data instead of
    /// failing the load, because the target legitimately knows it and still cannot assign it.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> is <see langword="null"/>.</exception>
    /// <exception cref="JsonException">
    /// The JSON is invalid, does not represent an object, or a property value cannot be deserialized
    /// to its expected type.
    /// </exception>
    public static Dictionary<string, JsonElement>? Deserialize(string json, IPropertyBag target, JsonSerializerOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        Dictionary<string, JsonElement>? additionalData = null;

        using var document = JsonDocument.Parse(json, s_documentOptions);
        JsonElement root = document.RootElement;

        foreach (JsonProperty property in root.EnumerateObject())
        {
            string name = property.Name;
            var value = property.Value;

            if (!target.TryGetPropertyType(name, out Type? type))
            {
                additionalData ??= [];
                additionalData[name] = value.Clone();
                continue;
            }

            var propertyValue = value.Deserialize(type, options);
            if (!target.TrySetProperty(name, propertyValue))
            {
                // The target knows the property but exposes no setter for it: the value stays with the additional
                // data, so the next save keeps it and the load does not fail over a property nobody can assign.
                additionalData ??= [];
                additionalData[name] = value.Clone();
            }
        }

        return additionalData;
    }

    /// <summary>
    /// Serializes an object's runtime state to a JSON string.
    /// </summary>
    /// <typeparam name="T">The declared type of the object.</typeparam>
    /// <param name="source">The object to serialize.</param>
    /// <param name="options">Options for JSON serialization.</param>
    /// <returns>A JSON string, or <see langword="null"/> if <paramref name="source"/> is <see langword="null"/>.</returns>
    public static string? Serialize<T>(T? source, JsonSerializerOptions? options = null)
    {
        if (source is null)
        {
            return null;
        }

        return JsonSerializer.Serialize(source, source.GetType(), options);
    }
}
